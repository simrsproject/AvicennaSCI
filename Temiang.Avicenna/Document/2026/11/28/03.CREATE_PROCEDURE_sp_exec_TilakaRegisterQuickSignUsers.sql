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

    -- Initialize output parameters
    SET @response = NULL;
    SET @httpStatus = NULL;

    -- Validate Base URL
    IF @baseUrl IS NULL OR LTRIM(RTRIM(@baseUrl)) = ''
    BEGIN
        THROW 51010, 'baseUrl wajib diisi.', 1;
    END;

    -- Validate Access Key
    IF @accessKey IS NULL OR LTRIM(RTRIM(@accessKey)) = ''
    BEGIN
        THROW 51011, 'accessKey wajib diisi.', 1;
    END;

    -- Validate Max
    IF @max <= 0 OR @max > 50
        SET @max = 10;

    -- Normalize Base URL
    SET @baseUrl = LTRIM(RTRIM(@baseUrl));

    IF RIGHT(@baseUrl, 1) = '/'
        SET @baseUrl = LEFT(@baseUrl, LEN(@baseUrl) - 1);

    -- API URL
    DECLARE @url VARCHAR(MAX);

    SET @url = @baseUrl
             + '/WebService/TilakaWS.asmx/ReconcileSigning';

    -- Build JSON Request Body
    DECLARE @body NVARCHAR(MAX);

    SELECT @body =
    (
        SELECT
            @accessKey AS accessKey,
            @max AS max
        FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
    );

    -- OLE Automation Variables
    DECLARE
        @obj INT = NULL,
        @hr INT = 0,
        @status INT = NULL,
        @msg VARCHAR(255) = NULL,
        @responseText NVARCHAR(4000) = NULL,
        @errorSource VARCHAR(255) = NULL,
        @errorDescription VARCHAR(4000) = NULL;

    BEGIN TRY

        -- Create HTTP Object
        EXEC @hr = sp_OACreate
            'MSXML2.ServerXMLHttp',
            @obj OUT;

        IF @hr <> 0
        BEGIN
            SET @msg = 'sp_OACreate MSXML2.ServerXMLHttp gagal.';
            GOTO OLE_ERROR;
        END;

        -- Open HTTP POST
        EXEC @hr = sp_OAMethod
            @obj,
            'open',
            NULL,
            'POST',
            @url,
            FALSE;

        IF @hr <> 0
        BEGIN
            SET @msg = 'sp_OAMethod open gagal.';
            GOTO OLE_ERROR;
        END;

        -- Set Content-Type
        EXEC @hr = sp_OAMethod
            @obj,
            'setRequestHeader',
            NULL,
            'Content-Type',
            'application/json';

        IF @hr <> 0
        BEGIN
            SET @msg = 'setRequestHeader Content-Type gagal.';
            GOTO OLE_ERROR;
        END;

        -- Set Accept
        EXEC @hr = sp_OAMethod
            @obj,
            'setRequestHeader',
            NULL,
            'Accept',
            'application/json';

        IF @hr <> 0
        BEGIN
            SET @msg = 'setRequestHeader Accept gagal.';
            GOTO OLE_ERROR;
        END;

        -- Send HTTP Request
        EXEC @hr = sp_OAMethod
            @obj,
            'send',
            NULL,
            @body;

        IF @hr <> 0
        BEGIN
            SET @msg = 'sp_OAMethod send gagal.';
            GOTO OLE_ERROR;
        END;

        -- Get HTTP Status
        EXEC @hr = sp_OAGetProperty
            @obj,
            'status',
            @status OUT;

        IF @hr <> 0
        BEGIN
            SET @msg = 'sp_OAGetProperty status gagal.';
            GOTO OLE_ERROR;
        END;

        SET @httpStatus = @status;

        -- Get Response Text (Intermediate Variable)
        EXEC @hr = sp_OAGetProperty
            @obj,
            'responseText',
            @responseText OUT;

        IF @hr <> 0
        BEGIN
            SET @msg = 'sp_OAGetProperty responseText gagal.';
            GOTO OLE_ERROR;
        END;

        -- Assign Response
        SET @response = @responseText;

        -- Destroy HTTP Object
        EXEC sp_OADestroy @obj;
        SET @obj = NULL;

        RETURN 0;

        -- OLE Automation Error Handler
        OLE_ERROR:

            EXEC sp_OAGetErrorInfo
                @obj,
                @errorSource OUT,
                @errorDescription OUT;

            IF @obj IS NOT NULL AND @obj <> 0
            BEGIN
                EXEC sp_OADestroy @obj;
                SET @obj = NULL;
            END;

            DECLARE @fullError NVARCHAR(2048);

            SET @fullError =
                CAST(@msg AS NVARCHAR(255))
                + N' HRESULT: '
                + CAST(@hr AS NVARCHAR(20))
                + N'. Source: '
                + ISNULL(CAST(@errorSource AS NVARCHAR(255)), N'')
                + N'. Description: '
                + ISNULL(CAST(@errorDescription AS NVARCHAR(4000)), N'');

            THROW 51013, @fullError, 1;

    END TRY
    BEGIN CATCH

        IF @obj IS NOT NULL AND @obj <> 0
        BEGIN
            EXEC sp_OADestroy @obj;
            SET @obj = NULL;
        END;

        THROW;

    END CATCH;
END;