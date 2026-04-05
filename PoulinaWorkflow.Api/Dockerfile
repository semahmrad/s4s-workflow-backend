FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["PoulinaWorkflow.Api/PoulinaWorkflow.Api.csproj", "PoulinaWorkflow.Api/"]
COPY ["PoulinaWorkflow.Application/PoulinaWorkflow.Application.csproj", "PoulinaWorkflow.Application/"]
COPY ["PoulinaWorkflow.Domain/PoulinaWorkflow.Domain.csproj", "PoulinaWorkflow.Domain/"]
COPY ["PoulinaWorkflow.Infrastructure/PoulinaWorkflow.Infrastructure.csproj", "PoulinaWorkflow.Infrastructure/"]
RUN dotnet restore "PoulinaWorkflow.Api/PoulinaWorkflow.Api.csproj"
COPY . .
WORKDIR /src/PoulinaWorkflow.Api
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PoulinaWorkflow.Api.dll"]
