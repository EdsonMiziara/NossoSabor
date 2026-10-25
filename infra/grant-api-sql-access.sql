-- Rode UMA vez no banco "sqldb-nossosabor", logado como o administrador Entra ID
-- (Portal do Azure > banco > Query editor, ou Azure Data Studio).
-- Troque o nome abaixo pelo nome do App Service (saída "apiName" do deploy).

CREATE USER [app-nossosabor-api-xxxxxxxx] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [app-nossosabor-api-xxxxxxxx];
ALTER ROLE db_datawriter ADD MEMBER [app-nossosabor-api-xxxxxxxx];
ALTER ROLE db_ddladmin  ADD MEMBER [app-nossosabor-api-xxxxxxxx]; -- necessário para aplicar as migrations
