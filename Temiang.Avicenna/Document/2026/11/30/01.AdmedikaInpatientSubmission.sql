IF OBJECT_ID('dbo.AdmedikaInpatientSubmission', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.AdmedikaInpatientSubmission
    (
        AdmedikaInpatientSubmissionID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        AdmedikaClaimTransactionID BIGINT NOT NULL,
        ServiceID VARCHAR(40) NOT NULL,
        FinalFlag CHAR(1) NULL,
        SubmissionStatus VARCHAR(20) NOT NULL,
        RequestJson NVARCHAR(MAX) NOT NULL,
        ResponseJson NVARCHAR(MAX) NULL,
        ReferenceID VARCHAR(30) NULL,
        FormFUrl NVARCHAR(MAX) NULL,
        CreatedDateTime DATETIME NOT NULL,
        CreatedByUserID VARCHAR(40) NOT NULL,
        CompletedDateTime DATETIME NULL,
        CONSTRAINT FK_AdmedikaInpatientSubmission_Claim FOREIGN KEY (AdmedikaClaimTransactionID)
            REFERENCES dbo.AdmedikaClaimTransaction(AdmedikaClaimTransactionID)
    );
    CREATE INDEX IX_AdmedikaInpatientSubmission_Claim
        ON dbo.AdmedikaInpatientSubmission(AdmedikaClaimTransactionID, AdmedikaInpatientSubmissionID);
END;
