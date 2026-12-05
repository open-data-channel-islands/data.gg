# data.gg

![](https://github.com/open-data-channel-islands/data.gg/blob/master/image.png)

## What?

data.gg is the brain-child of [Jason Magee](http://jasemagee.com/) and Kieran Senior with the aim of providing all Bailiwick of Guernsey-related data to the public through an easily accessible API in many formats which suit those using it. Currently we support XML, JSON, HTML and soon we shall be supporting Object data formats along with gzipped formats of all.

## Why?

Because we are far behind other places in the world, and to push forward with software we need one thing: data. The problem is that data isn't readily available and is hidden away in PDF files or random HTML pages with no apparent structure. We had many ideas we wanted to 'get out there' but for each project we needed an API to integrate with, and so data.gg was born.

## Contributing

The site is an ASP.NET Core application; the solution is in [/src](src).

All the data is in [/src/DataGg.Database/Data](src/DataGg.Database/Data) as JSON files, one per dataset with one row per line. [index.json](src/DataGg.Database/Data/index.json) lists the topics and their datasets, including each dataset's source, the date it was last updated and the period its data runs to. To update a dataset, edit its file and change `Updated` and `DataTo` for it in the index. The tests in `DataGg.Test` check that every file still loads.

## Contributors

[Adrian Ritchie](https://twitter.com/gringod)
[Alex Cassells](https://twitter.com/alexcassells)
[Alex Bush](https://twitter.com/alextbush)
