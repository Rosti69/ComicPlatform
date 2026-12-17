# ComicPlatform
<<<<<<< HEAD

## SQL Server connection

`ComicPlatform.Web/appsettings.json` connects to SQL Server at `localhost,1433`.
When running SQL Server in Docker, publish container port 1433 to host port 1433
and set the container's `sa` password to the password in that connection string.
If you use a different password or host port, update the connection string there.

Run `ComicPlatform.Web` from Visual Studio after the SQL Server container is ready.
In Development, the app applies pending migrations and seeds roles on startup.
The checked-in password is for local development only.
=======
Digital Comics Platform
>>>>>>> 6d54e1100a9b567f140098c0458f263860d10fec
