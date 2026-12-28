;WITH LatestSigned AS
(
    SELECT
        qr.CasemixFileID,
        qr.SignedFilePath,
        ROW_NUMBER() OVER (
            PARTITION BY qr.CasemixFileID
            ORDER BY qr.QuickSignRequestID DESC
        ) AS rn
    FROM dbo.TilakaQuickSignRequest qr
    WHERE qr.CasemixFileID IS NOT NULL
      AND qr.SignedFilePath IS NOT NULL
      AND qr.SignedFilePath <> ''
)
UPDATE cf
SET
    cf.DownloadPath = ls.SignedFilePath,
    cf.LastUpdateDateTime = GETDATE(),
    cf.LastUpdateByUserID = 'TILAKA-BACKFILL'
FROM dbo.TilakaCasemixFile cf
INNER JOIN LatestSigned ls
    ON ls.CasemixFileID = cf.CasemixFileID
   AND ls.rn = 1
WHERE (cf.DownloadPath IS NULL OR cf.DownloadPath = '')
  AND (cf.IsDeleted = 0 OR cf.IsDeleted IS NULL);
GO
