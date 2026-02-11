CREATE PROCEDURE "GetUser"(Id INT)
RETURNS (Name "MyText")
AS
BEGIN
    FOR
        SELECT "Name"
        FROM "Users"
        WHERE "Id" = :Id
        INTO :Name
    DO
        SUSPEND;
END;
