/* data.gg — the quiz. The page carries every question that can be asked; this draws a round of ten. */
(function () {
    'use strict';

    var ROUND = 10;
    var root = document.querySelector('[data-quiz]');
    if (!root) return;

    var pool;
    try {
        pool = JSON.parse(root.querySelector('[data-quiz-data]').textContent);
    } catch (e) {
        return;
    }

    function find(name) { return root.querySelector('[data-quiz-' + name + ']'); }

    var start = find('start'), play = find('play'), end = find('end');
    var count = find('count'), score = find('score'), bar = find('bar');
    var text = find('text'), options = find('options');
    var feedback = find('feedback'), verdict = find('verdict'), explain = find('explain'), chart = find('chart');
    var next = find('next');
    var result = find('result'), message = find('message'), review = find('review');
    var again = find('again'), switchLevel = find('switch'), share = find('share'), shareStatus = find('share-status');

    var LEVELS = { kids: 'Kids', adults: 'Grown-ups' };
    var level, round, index, right, answers;

    function shuffle(list) {
        var copy = list.slice();
        for (var i = copy.length - 1; i > 0; i--) {
            var j = Math.floor(Math.random() * (i + 1));
            var held = copy[i];
            copy[i] = copy[j];
            copy[j] = held;
        }
        return copy;
    }

    /** Ten questions for the level, never two about the same figure. */
    function draw(forLevel) {
        var seen = {}, drawn = [];
        shuffle(pool.filter(function (q) { return q.level === forLevel; })).forEach(function (q) {
            if (drawn.length < ROUND && !seen[q.key]) {
                seen[q.key] = true;
                drawn.push(q);
            }
        });
        return drawn;
    }

    function show(section) {
        [start, play, end].forEach(function (el) { el.hidden = el !== section; });
    }

    function begin(forLevel) {
        level = forLevel;
        round = draw(level);
        index = 0;
        right = 0;
        answers = [];
        show(play);
        ask();
    }

    function ask() {
        var question = round[index];

        count.textContent = 'Question ' + (index + 1) + ' of ' + round.length;
        score.textContent = 'Score: ' + right;
        bar.style.width = (index / round.length * 100) + '%';
        text.textContent = question.text;

        options.textContent = '';
        question.options.forEach(function (label, i) {
            var button = document.createElement('button');
            button.type = 'button';
            button.className = 'quiz-option';
            button.textContent = label;
            button.addEventListener('click', function () { answer(i); });
            options.appendChild(button);
        });

        feedback.hidden = true;
        next.hidden = true;
        text.focus();
    }

    function answer(chosen) {
        var question = round[index];
        var correct = chosen === question.answer;
        if (correct) right++;
        answers.push({ question: question, chosen: chosen, correct: correct });

        Array.prototype.forEach.call(options.children, function (button, i) {
            button.disabled = true;
            if (i === question.answer) {
                button.classList.add('is-right');
                button.textContent = '✓ ' + button.textContent;
            } else if (i === chosen) {
                button.classList.add('is-wrong');
                button.textContent = '✗ ' + button.textContent;
            }
        });

        verdict.textContent = correct ? 'Correct!' : 'Not quite. The answer is ' + question.options[question.answer] + '.';
        verdict.className = 'quiz-verdict ' + (correct ? 'is-right' : 'is-wrong');
        explain.textContent = question.explain;
        chart.parentNode.hidden = !question.url;
        if (question.url) chart.href = question.url;

        score.textContent = 'Score: ' + right;
        bar.style.width = ((index + 1) / round.length * 100) + '%';
        feedback.hidden = false;
        next.textContent = index + 1 < round.length ? 'Next question' : 'See my score';
        next.hidden = false;
        next.focus();
    }

    function praise(share) {
        if (share === 1) return 'Full marks! You know Guernsey inside out.';
        if (share >= 0.8) return 'Brilliant. You really know your island.';
        if (share >= 0.6) return 'Good going. A few of those were tricky.';
        if (share >= 0.4) return 'Not bad. Have another go and see if you can beat it.';
        return 'Tough round! The charts have all the answers if you fancy a look.';
    }

    function finish() {
        result.textContent = 'You scored ' + right + ' out of ' + round.length;
        message.textContent = praise(right / round.length);
        switchLevel.textContent = 'Try the ' + LEVELS[level === 'kids' ? 'adults' : 'kids'].toLowerCase() + ' quiz';
        shareStatus.textContent = '';

        review.textContent = '';
        answers.forEach(function (given) {
            var item = document.createElement('li');
            item.className = given.correct ? 'is-right' : 'is-wrong';

            var asked = document.createElement('div');
            asked.textContent = (given.correct ? '✓ ' : '✗ ') + given.question.text;
            item.appendChild(asked);

            var detail = document.createElement('div');
            detail.className = 'quiz-small';
            detail.textContent = 'Answer: ' + given.question.options[given.question.answer] + '. '
                + (given.correct ? '' : 'You said ' + given.question.options[given.chosen] + '. ')
                + given.question.explain + ' ';
            if (given.question.url) {
                var link = document.createElement('a');
                link.href = given.question.url;
                link.textContent = 'See the chart';
                detail.appendChild(link);
            }
            item.appendChild(detail);

            review.appendChild(item);
        });

        show(end);
        result.focus();
    }

    root.querySelectorAll('[data-quiz-level]').forEach(function (button) {
        button.addEventListener('click', function () { begin(button.getAttribute('data-quiz-level')); });
    });

    next.addEventListener('click', function () {
        index++;
        if (index < round.length) ask(); else finish();
    });

    again.addEventListener('click', function () { begin(level); });
    switchLevel.addEventListener('click', function () { begin(level === 'kids' ? 'adults' : 'kids'); });

    share.addEventListener('click', function () {
        var line = 'I scored ' + right + ' out of ' + round.length + ' on the data.gg Guernsey quiz ('
            + LEVELS[level].toLowerCase() + '). Can you beat it? ' + location.origin + '/Quiz';

        if (navigator.clipboard && navigator.clipboard.writeText) {
            navigator.clipboard.writeText(line).then(
                function () { shareStatus.textContent = 'Copied. Paste it wherever you like.'; },
                function () { shareStatus.textContent = line; });
        } else {
            shareStatus.textContent = line;
        }
    });

    root.hidden = false;
}());
