FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /source
COPY Directory.Build.props Directory.Build.targets Directory.Packages.props ./
COPY src/ src/
ARG PROJECT
RUN dotnet publish src/MiniOrderManagement.${PROJECT}/MiniOrderManagement.${PROJECT}.csproj -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /publish/ .
USER $APP_UID

FROM runtime AS api
EXPOSE 8080
ENTRYPOINT ["dotnet", "MiniOrderManagement.Api.dll"]

FROM runtime AS worker
ENTRYPOINT ["dotnet", "MiniOrderManagement.Worker.dll"]
