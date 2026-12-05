/*
    8. Tidy topic descriptions

    Rewords five topic descriptions. Each update only applies while the old wording is still there,
    so the script can be run more than once. The old wording is kept below to undo by hand.
*/

UPDATE dbo.DataCategory SET [Desc] = 'Fires, false alarms and other incidents attended'
WHERE Stub = 'FireAndRescue' AND [Desc] = 'Things the Fire & Rescue department deal with'

UPDATE dbo.DataCategory SET [Desc] = 'Detailed quarterly house prices from 1981 to today'
WHERE Stub = 'Housing' AND [Desc] = 'Detailed quarterly house prices since 1981 to today'

UPDATE dbo.DataCategory SET [Desc] = 'Flight details refreshed live from Guernsey Airport'
WHERE Stub = 'Flights' AND [Desc] = 'Flight details refreshed on the fly from the Guernsey Airport'

UPDATE dbo.DataCategory SET [Desc] = 'Sailing details refreshed live from Guernsey Harbour'
WHERE Stub = 'Sailings' AND [Desc] = 'Sailing details refreshed on the fly from the Guernsey Harbour'

UPDATE dbo.DataCategory SET [Desc] = 'Electricity, gas, oil and renewable energy'
WHERE Stub = 'Energy' AND [Desc] = 'Electricity, nuclear, oil, gas, etc.'
