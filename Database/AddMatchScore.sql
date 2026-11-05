IF COL_LENGTH('dbo.Matches', 'Score') IS NULL
BEGIN
    ALTER TABLE dbo.Matches
    ADD Score nvarchar(20) NULL;
END;
