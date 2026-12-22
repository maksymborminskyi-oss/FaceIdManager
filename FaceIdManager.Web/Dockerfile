FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY FaceIdManager.Web/FaceIdManager.Web.csproj FaceIdManager.Web/

RUN dotnet restore FaceIdManager.Web/FaceIdManager.Web.csproj

COPY FaceIdManager.Web/ FaceIdManager.Web/

WORKDIR /src/FaceIdManager.Web

RUN dotnet publish FaceIdManager.Web.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "FaceIdManager.Web.dll"]