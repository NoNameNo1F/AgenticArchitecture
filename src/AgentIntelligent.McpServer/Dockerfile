FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /repo

COPY AgenticArchitecture.sln .
COPY src/AgentIntelligent.McpServer/AgentIntelligent.McpServer.csproj           src/AgentIntelligent.McpServer/
COPY src/AgentIntelligent.Application/AgentIntelligent.Application.csproj       src/AgentIntelligent.Application/
COPY src/AgentIntelligent.Domain/AgentIntelligent.Domain.csproj                 src/AgentIntelligent.Domain/
COPY src/AgentIntelligent.Infrastructure/AgentIntelligent.Infrastructure.csproj src/AgentIntelligent.Infrastructure/
COPY src/AgenticArchitecture/AgenticArchitecture.csproj                          src/AgenticArchitecture/
COPY src/AgentIntelligent/AgentIntelligent.csproj                                src/AgentIntelligent/

# Restore the full solution so all transitive packages are cached (Docker layer cache key:
# the csproj files above — unchanged deps = cached restore layer).
RUN dotnet restore AgenticArchitecture.sln

COPY src/ src/

# Do NOT pass --no-restore: build-time-only packages (e.g. EF Core analyzers, PrivateAssets=all)
# are placed in a separate NuGet cache subfolder that publish resolves via its own asset walk.
# Omitting the flag lets publish find them; the global package cache makes the re-resolve fast.
RUN dotnet publish src/AgentIntelligent.McpServer/AgentIntelligent.McpServer.csproj \
    -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "AgentIntelligent.McpServer.dll"]
