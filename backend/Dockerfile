FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY HLFinance.slnx ./
COPY src/HLFinance.Domain/HLFinance.Domain.csproj src/HLFinance.Domain/
COPY src/HLFinance.Application/HLFinance.Application.csproj src/HLFinance.Application/
COPY src/HLFinance.Infrastructure/HLFinance.Infrastructure.csproj src/HLFinance.Infrastructure/
COPY src/HLFinance.API/HLFinance.API.csproj src/HLFinance.API/
RUN dotnet restore src/HLFinance.API/HLFinance.API.csproj

COPY src/ src/
RUN dotnet publish src/HLFinance.API/HLFinance.API.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "HLFinance.API.dll"]
