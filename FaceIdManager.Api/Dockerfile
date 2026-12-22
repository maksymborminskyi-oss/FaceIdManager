FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY FaceIdManager.Api/FaceIdManager.Api.csproj FaceIdManager.Api/

RUN dotnet restore FaceIdManager.Api/FaceIdManager.Api.csproj

COPY FaceIdManager.Api/ FaceIdManager.Api/

WORKDIR /src/FaceIdManager.Api

RUN dotnet publish FaceIdManager.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "FaceIdManager.Api.dll"]
