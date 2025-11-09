# https://github.com/dotnet/dotnet-docker/blob/main/samples/README.md
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /source

# Copy project file and restore as distinct layers
COPY myrssreader/*.csproj myrssreader/
RUN dotnet restore -a $TARGETARCH myrssreader/myrssreader.csproj

# Copy source code app
COPY --link myrssreader/. myrssreader/


# test-build builds the xUnit test project
FROM build AS test-build
COPY --link tests/*.csproj tests/
WORKDIR /source/tests
RUN dotnet restore
COPY --link tests/. .
RUN dotnet build --no-restore


# test-entrypoint exposes tests as the default executable for the stage
FROM test-build AS test
ENTRYPOINT ["dotnet", "test", "--no-build", "--logger:trx"]


# publish builds and publishes myrssreader
FROM build AS publish
WORKDIR /source/myrssreader
RUN dotnet publish -a $TARGETARCH --no-restore -o /app

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0
EXPOSE 8080
WORKDIR /app
COPY --link --from=publish /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "myrssreader.dll"]
