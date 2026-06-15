# Stage 1 — build/publish
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY dotnetapp/dotnetapp.csproj dotnetapp/
RUN dotnet restore dotnetapp/dotnetapp.csproj
COPY dotnetapp/ dotnetapp/
RUN dotnet publish dotnetapp/dotnetapp.csproj -c Release -o /publish

# Stage 2 — runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "dotnetapp.dll"]
