/*
    7. Dataset metadata and version guard rails

    Everything here is additive: no column, row or procedure parameter that exists today is removed
    or changed in meaning, so the site keeps working whether or not the matching code is deployed.
    Each step checks before it acts, so the script can be run more than once.

    Checked against the database on 5 Dec 2026 before writing this:
      - DataJson has 74 rows, none of them drafts
      - every DataJson.Json value passes ISJSON
      - no two rows share the same (DataSetId, Stamp)
    If either of the last two stops being true, steps 3 and 4 fail and change nothing.

    How to undo is at the bottom.
*/

SET XACT_ABORT ON
GO

/* ---------------------------------------------------------------------------------------------
   1. Unit and notes for each dataset

   Unit  - what the figures are measured in, when one unit covers the dataset ("Passengers",
           "Thousand tonnes", "GBP million"). Leave NULL when the columns have different units
           and describe them in Notes instead.
   Notes - anything a reader needs to interpret the data: mixed units, breaks in the series,
           what an unlabelled column means.

   Both start empty. They are not filled in here because the units the charts use today were
   partly assumed (waste, bank deposits, earnings); they should be set from the source.
   --------------------------------------------------------------------------------------------- */

IF COL_LENGTH('dbo.DataSet', 'Unit') IS NULL
    ALTER TABLE dbo.DataSet ADD Unit VARCHAR(50) NULL
GO

IF COL_LENGTH('dbo.DataSet', 'Notes') IS NULL
    ALTER TABLE dbo.DataSet ADD Notes VARCHAR(500) NULL
GO

/* ---------------------------------------------------------------------------------------------
   2. The period each version runs to

   Stamp is when a version was loaded. DataTo is the last day the data in it covers, so the site
   can say "data to Sep 2026" as well as "updated 5 Dec 2026". NULL means not recorded.
   --------------------------------------------------------------------------------------------- */

IF COL_LENGTH('dbo.DataJson', 'DataTo') IS NULL
    ALTER TABLE dbo.DataJson ADD DataTo DATE NULL
GO

-- The six versions loaded on 5 Dec 2026 (inflation x3, house prices x2, bus usage) all run to
-- the end of September 2026.
UPDATE dbo.DataJson
SET DataTo = '2026-09-30'
WHERE Id IN (69, 70, 71, 72, 73, 74)
  AND Stamp = '2026-12-05 06:19:11'
  AND DataTo IS NULL
GO

/* ---------------------------------------------------------------------------------------------
   3. Only valid JSON can be stored
   --------------------------------------------------------------------------------------------- */

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_DataJson_Json_IsJson')
    ALTER TABLE dbo.DataJson WITH CHECK
        ADD CONSTRAINT CK_DataJson_Json_IsJson CHECK (ISJSON([Json]) = 1)
GO

/* ---------------------------------------------------------------------------------------------
   4. One version per dataset per moment, and a fast "latest version" lookup
   --------------------------------------------------------------------------------------------- */

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_DataJson_DataSetId_Stamp' AND object_id = OBJECT_ID('dbo.DataJson'))
    CREATE UNIQUE NONCLUSTERED INDEX UX_DataJson_DataSetId_Stamp
        ON dbo.DataJson (DataSetId, Stamp DESC)
        INCLUDE (Draft)
GO

/* ---------------------------------------------------------------------------------------------
   5. GetData returns only the current version of each dataset

   It used to return every version of every dataset, JSON included, and leave the site to pick
   one. The first two result sets are unchanged. The third now has at most one row per dataset:
   the newest version that is not a draft.
   --------------------------------------------------------------------------------------------- */

CREATE OR ALTER PROCEDURE dbo.GetData
AS
BEGIN
    SET NOCOUNT ON

    SELECT * FROM dbo.DataCategory

    SELECT * FROM dbo.DataSet

    SELECT DJ.*
    FROM dbo.DataJson DJ
    WHERE DJ.Id = (
        SELECT TOP 1 Latest.Id
        FROM dbo.DataJson Latest
        WHERE Latest.DataSetId = DJ.DataSetId AND Latest.Draft = 0
        ORDER BY Latest.Stamp DESC, Latest.Id DESC
    )
END
GO

/* ---------------------------------------------------------------------------------------------
   6. Loading a version as a draft, then publishing it

   InsertDataJson keeps its three parameters and still publishes straight away when called the
   old way. Two optional parameters are added:
     @Draft  = 1 stores the version without making it live
     @DataTo   records the period the data runs to (step 2)
   It now also returns the new row's Id.

   PublishDataJson makes a draft live. It moves Stamp to the moment of publishing so the draft
   becomes the newest version even if a later one was loaded in between.
   --------------------------------------------------------------------------------------------- */

CREATE OR ALTER PROCEDURE dbo.InsertDataJson
    @DataSetId INT,
    @Stamp DATETIME,
    @Json NVARCHAR(MAX),
    @Draft BIT = 0,
    @DataTo DATE = NULL
AS
BEGIN
    SET NOCOUNT ON

    INSERT INTO dbo.DataJson (DataSetId, Stamp, Draft, [Json], DataTo)
        VALUES(@DataSetId, @Stamp, @Draft, @Json, @DataTo)

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS Id
END
GO

CREATE OR ALTER PROCEDURE dbo.PublishDataJson
    @Id INT,
    @Stamp DATETIME = NULL
AS
BEGIN
    SET NOCOUNT ON

    UPDATE dbo.DataJson
    SET Draft = 0,
        Stamp = ISNULL(@Stamp, GETDATE())
    WHERE Id = @Id AND Draft = 1

    IF @@ROWCOUNT = 0
        THROW 50000, 'PublishDataJson: no draft with that Id.', 1
END
GO

/* ---------------------------------------------------------------------------------------------
   Checks to run afterwards (read-only)
   --------------------------------------------------------------------------------------------- */

-- Should list every dataset that has data exactly once, with its newest stamp.
-- EXEC dbo.GetData

-- Datasets still missing a unit or the period their data runs to:
-- SELECT DC.Name AS Category, DS.Name AS DataSet, DS.Unit, DS.Notes, DJ.Stamp, DJ.DataTo
-- FROM dbo.DataSet DS
-- JOIN dbo.DataCategory DC ON DC.Id = DS.DataCategoryId
-- OUTER APPLY (SELECT TOP 1 * FROM dbo.DataJson X WHERE X.DataSetId = DS.Id AND X.Draft = 0 ORDER BY X.Stamp DESC) DJ
-- ORDER BY DC.Name, DS.Name

/* ---------------------------------------------------------------------------------------------
   To undo

   DROP PROCEDURE dbo.PublishDataJson
   -- then re-create dbo.GetData and dbo.InsertDataJson as they were (see "1. Up from original.sql" and "2. New.sql")
   DROP INDEX UX_DataJson_DataSetId_Stamp ON dbo.DataJson
   ALTER TABLE dbo.DataJson DROP CONSTRAINT CK_DataJson_Json_IsJson
   ALTER TABLE dbo.DataJson DROP COLUMN DataTo
   ALTER TABLE dbo.DataSet DROP COLUMN Notes
   ALTER TABLE dbo.DataSet DROP COLUMN Unit
   --------------------------------------------------------------------------------------------- */
