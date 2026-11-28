SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF OBJECT_ID('dbo.sp_exec_TilakaRegisterQuickSignUsers', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_exec_TilakaRegisterQuickSignUsers
GO

CREATE PROCEDURE dbo.sp_exec_TilakaRegisterQuickSignUsers
    @accessKey   VARCHAR(100),
    @response    NVARCHAR(MAX) OUTPUT,
    @httpStatus  INT OUTPUT,
    @max         INT = 10,
    @baseUrl     VARCHAR(500) = 'https://avi.rsimmanuel.net:8085' -- GANTI dengan host Avicenna
AS
BEGIN
    SET NOCOUNT ON;

    IF @baseUrl IS NULL OR LTRIM(RTRIM(@baseUrl)) = ''
    BEGIN
        THROW 51020, 'baseUrl wajib diisi.', 1;
    END

    IF @accessKey IS NULL OR LTRIM(RTRIM(@accessKey)) = ''
    BEGIN
        THROW 51021, 'accessKey wajib diisi.', 1;
    END

    IF @max <= 0 OR @max > 50
        SET @max = 10;

    SET @baseUrl = LTRIM(RTRIM(@baseUrl));
    IF RIGHT(@baseUrl, 1) = '/'
        SET @baseUrl = LEFT(@baseUrl, LEN(@baseUrl) - 1);

    DECLARE @url VARCHAR(MAX) =
        @baseUrl + '/WebService/TilakaWS.asmx/RegisterQuickSignUsers';

    DECLARE @body NVARCHAR(MAX) =
        (SELECT @accessKey AS accessKey, @max AS max
         FOR JSON PATH, WITHOUT_ARRAY_WRAPPER);

    DECLARE @obj INT = NULL,
            @hr INT,
            @status INT,
            @msg VARCHAR(255);

    EXEC @hr = sp_OACreate 'MSXML2.ServerXMLHttp', @obj OUT;
    IF @hr <> 0
    BEGIN
        IF @obj IS NOT NULL AND @obj <> 0 EXEC sp_OADestroy @obj;
        THROW 51022, 'sp_OACreate MSXML2.ServerXMLHttp gagal.', 1;
    END

    EXEC @hr = sp_OAMethod @obj, 'open', NULL, 'POST', @url, FALSE;
    IF @hr <> 0
    BEGIN
        SET @msg = 'sp_OAMethod open gagal.';
        GOTO eh;
    END

    EXEC @hr = sp_OAMethod @obj, 'setRequestHeader',
        NULL, 'Content-Type', 'application/json';
    IF @hr <> 0
    BEGIN
        SET @msg = 'sp_OAMethod setRequestHeader Content-Type gagal.';
        GOTO eh;
    END

    EXEC @hr = sp_OAMethod @obj, 'setRequestHeader',
        NULL, 'Accept', 'application/json';
    IF @hr <> 0
    BEGIN
        SET @msg = 'sp_OAMethod setRequestHeader Accept gagal.';
        GOTO eh;
    END

    EXEC @hr = sp_OAMethod @obj, 'send', NULL, @body;
    IF @hr <> 0
    BEGIN
        SET @msg = 'sp_OAMethod send gagal.';
        GOTO eh;
    END

    EXEC @hr = sp_OAGetProperty @obj, 'status', @status OUT;
    IF @hr <> 0
    BEGIN
        SET @msg = 'sp_OAGetProperty status gagal.';
        GOTO eh;
    END

    EXEC @hr = sp_OAGetProperty @obj, 'responseText', @response OUT;
    IF @hr <> 0
    BEGIN
        SET @msg = 'sp_OAGetProperty responseText gagal.';
        GOTO eh;
    END

    SET @httpStatus = @status;
    EXEC sp_OADestroy @obj;
    RETURN 0;

eh:
    IF @obj IS NOT NULL AND @obj <> 0 EXEC sp_OADestroy @obj;
    THROW 51023, @msg, 1;
END
GO
