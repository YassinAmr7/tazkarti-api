# Build stage: restore and publish the API with the .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# restore first, so packages are cached when only code changes
COPY Tazkarti.API/Tazkarti.API.csproj Tazkarti.API/
RUN dotnet restore Tazkarti.API/Tazkarti.API.csproj

COPY Tazkarti.API/ Tazkarti.API/
RUN dotnet publish Tazkarti.API/Tazkarti.API.csproj -c Release -o /app/publish --no-restore

# Run stage: only the ASP.NET runtime and the published files
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/publish .

# default port; Render overrides it with its PORT variable
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Tazkarti.API.dll"]
