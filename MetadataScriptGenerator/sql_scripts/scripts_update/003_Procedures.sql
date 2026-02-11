ALTER PROCEDURE "GetUser"(Id INT, Address INT)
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

CREATE PROCEDURE "GetUserDetails"(Id INT)
RETURNS (Name "MyText")
AS
BEGIN
  -- przykładowa procedura
  SUSPEND;
END;