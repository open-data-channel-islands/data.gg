#!/usr/bin/perl
# Builds the two Deputies datasets from the States' voting records API.
#
#   1. Fetch into an empty folder:
#        https://statesvoting-records.gov.gg/api/Deputies        -> deputies.json
#        https://statesvoting-records.gov.gg/api/Deputy/{id}     -> deputy-{id}.json, one per member (about 1.4 MB each)
#   2. perl tools/deputies/build.pl <that folder> src/DataGg.Database/Data/deputies
#
# It writes voting.json and meetings.json, checks every count against the totals the API publishes for each
# proposition, and prints the photo address of each member (id, tab, address) for copying into
# src/DataGg.Web/wwwroot/images/deputies/{id}.jpg.
use strict; use warnings; use JSON::PP; use utf8;

my ($in, $out) = @ARGV; die "usage: build.pl <fetched folder> <output folder>\n" unless $in && $out;
sub slurp { my $f = shift; open my $h, '<:raw', $f or die "$f: $!"; local $/; decode_json(<$h>) }

my %key = (Pour => 'Pour', Contre => 'Contre', NeVotePas => 'Ne vote pas', DidNotVote => 'Did not vote', NotPresent => 'Absent');
my @order = ('Pour', 'Contre', 'Ne vote pas', 'Did not vote', 'Absent');
my $site = 'https://statesvoting-records.gov.gg';

my %warned;
# The meeting date as entered is used unless it is more than three days from when voting actually opened, which
# marks a typing slip at the source (two meetings so far); then the day voting opened is used instead.
sub days { my ($y, $m, $d) = split /-/, shift; require Time::Local; Time::Local::timegm(0, 0, 0, $d, $m - 1, $y) / 86400 }
sub meeting_date {
    my $m = shift; my $entered = substr($m->{meetingDate} // '', 0, 10); my $opened = substr($m->{start} // '', 0, 10);
    return $opened unless $entered;
    return $entered unless $opened;
    if (abs(days($entered) - days($opened)) > 3) { print STDERR "meeting $m->{meetingId}: entered as $entered, voting opened $opened; using $opened
" unless $warned{ $m->{meetingId} }++; return $opened }
    return $entered;
}
my (@members, %meeting, %published, %counted, $latest);
for my $summary (sort { $a->{id} <=> $b->{id} } @{ slurp("$in/deputies.json") }) {
    my $d = slurp("$in/deputy-$summary->{id}.json");
    my %n = map { $_ => 0 } @order; my ($first, $last);
    for my $m (@{ $d->{meetings} }) {
        my $date = meeting_date($m);
        my $mm = $meeting{ $m->{meetingId} } //= { Date => $date, Title => $m->{title}, Record => $site . $m->{permalink}, props => {}, map { $_ => 0 } @order };
        for my $s (@{ $m->{suites} }) {
            for my $p (@{ $s->{propositions} }) {
                next unless $p->{status} eq 'Finished';
                my $k = $key{ $p->{deputyVote} } // die "unknown vote $p->{deputyVote}";
                $n{$k}++; $counted{ $p->{propositionId} }{$k}++;
                $mm->{props}{ $p->{propositionId} } //= $p->{propositionVoteSummary};
                $published{ $p->{propositionId} } //= $p->{propositionVoteSummary};
                $first = $date if !defined $first || $date lt $first;
                $last = $date if !defined $last || $date gt $last;
            }
        }
    }
    my $votes = 0; $votes += $n{$_} for @order;
    next unless $votes;
    my $name = $d->{displayName} // ''; $name =~ s/^\s+|\s+$//g;
    $name = "$2 $1" if $name =~ /^([^,]+),\s*(.+)$/;
    $latest = $last if !defined $latest || $last gt $latest;
    push @members, { id => $d->{id}, name => $name, first => $first, last => $last, votes => $votes, n => {%n}, image => $d->{imageUrl} };
}

# Meeting totals come from the totals the API publishes for each proposition. Member counts come from each member's own
# record. Where a proposition's published total is higher than the members' votes add up to, a vote was cast by someone
# the API no longer lists; those are reported here and stay out of the member counts. The reverse would be a bug.
my %field = ('Pour' => 'pour', 'Contre' => 'contre', 'Ne vote pas' => 'neVotePas', 'Did not vote' => 'didNotVote', 'Absent' => 'absent');
my $unlisted = 0;
for my $id (keys %published) {
    for (@order) {
        my $mine = $counted{$id}{$_} // 0; my $theirs = $published{$id}{ $field{$_} } // 0;
        die "proposition $id: counted $mine $_ but only $theirs published
" if $mine > $theirs;
        $unlisted += $theirs - $mine;
    }
}
print STDERR "$unlisted votes are in the published totals but belong to no listed member
" if $unlisted;
for my $m (values %meeting) { for my $p (values %{ $m->{props} }) { $m->{$_} += ($p->{ $field{$_} } // 0) for @order } }

sub pct { sprintf('%.1f', 100 * $_[0] / $_[1]) + 0 }
my $json = JSON::PP->new->canonical(0)->utf8;
sub row { my @pairs = @_; my @parts; while (@pairs) { my ($k, $v) = splice @pairs, 0, 2; push @parts, $json->allow_nonref->encode($k) . ':' . (ref $v ? $$v : $json->allow_nonref->encode($v)); } '{' . join(',', @parts) . '}' }
sub save { my ($f, @rows) = @_; open my $h, '>:raw', $f or die "$f: $!"; print $h "[\n  " . join(",\n  ", @rows) . "\n]\n"; close $h }

save("$out/voting.json", map {
    my $m = $_;
    row('Id' => \$m->{id}, 'Name' => $m->{name}, 'Photo' => "/images/deputies/$m->{id}.jpg", 'Profile' => "$site/Deputies/Details/$m->{id}",
        'Current' => \($m->{last} eq $latest ? 'true' : 'false'), 'First vote' => $m->{first}, 'Last vote' => $m->{last},
        'Votes' => \$m->{votes}, (map { $_ => \$m->{n}{$_} } @order),
        'Present percent' => \pct($m->{votes} - $m->{n}{'Absent'}, $m->{votes}))
} sort { lc((split ' ', $a->{name})[-1]) cmp lc((split ' ', $b->{name})[-1]) || $a->{name} cmp $b->{name} } @members);

save("$out/meetings.json", map {
    my $m = $_; my $all = 0; $all += $m->{$_} for @order;
    row('Date' => $m->{Date}, 'Title' => $m->{Title}, 'Record' => $m->{Record}, 'Votes held' => \scalar(keys %{ $m->{props} }),
        (map { $_ => \$m->{$_} } @order), 'Absent percent' => \pct($m->{'Absent'}, $all))
} sort { $a->{Date} cmp $b->{Date} } grep { keys %{ $_->{props} } } values %meeting);

printf STDERR "%d members, %d meetings with votes, %d propositions, latest meeting %s\n", scalar @members, scalar(grep { keys %{ $_->{props} } } values %meeting), scalar keys %published, $latest;
print "$_->{id}\t" . ($_->{image} // '') . "\n" for @members;
