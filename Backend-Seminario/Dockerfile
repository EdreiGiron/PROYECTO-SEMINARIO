FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY api/RedDiff.Api.csproj ./api/RedDiff.Api.csproj
RUN dotnet restore ./api/RedDiff.Api.csproj

COPY . .

WORKDIR /src/api
RUN dotnet publish -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://0.0.0.0:5050
EXPOSE 5050
ENTRYPOINT ["dotnet", "RedDiff.Api.dll"]
