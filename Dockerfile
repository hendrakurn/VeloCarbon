FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/VeloCarbon.Core/VeloCarbon.Core.csproj src/VeloCarbon.Core/
COPY src/VeloCarbon.Infrastructure/VeloCarbon.Infrastructure.csproj src/VeloCarbon.Infrastructure/
COPY src/VeloCarbon.Api/VeloCarbon.Api.csproj src/VeloCarbon.Api/
RUN dotnet restore src/VeloCarbon.Api/VeloCarbon.Api.csproj

COPY src/VeloCarbon.Core/ src/VeloCarbon.Core/
COPY src/VeloCarbon.Infrastructure/ src/VeloCarbon.Infrastructure/
COPY src/VeloCarbon.Api/ src/VeloCarbon.Api/
RUN dotnet publish src/VeloCarbon.Api/VeloCarbon.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=7860
EXPOSE 7860
ENTRYPOINT ["dotnet", "VeloCarbon.Api.dll"]
