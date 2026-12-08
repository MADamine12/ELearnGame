FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["src/LearnRealm.Web/LearnRealm.Web.csproj", "src/LearnRealm.Web/"]
COPY ["src/LearnRealm.Application/LearnRealm.Application.csproj", "src/LearnRealm.Application/"]
COPY ["src/LearnRealm.Domain/LearnRealm.Domain.csproj", "src/LearnRealm.Domain/"]
RUN dotnet restore "src/LearnRealm.Web/LearnRealm.Web.csproj"
COPY . .
RUN dotnet publish "src/LearnRealm.Web/LearnRealm.Web.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "LearnRealm.Web.dll"]
