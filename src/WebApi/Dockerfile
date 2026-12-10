# syntax=docker/dockerfile:1

# names registry.suse.com/bci/dotnet-aspnet:10.0.15 by digest, so that a rebuild starts from the same image
FROM registry.suse.com/bci/dotnet-aspnet@sha256:dcfe36942119ec70233ae4dabb5409bd86e9ae688974935410ce19b71e777573 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# names registry.suse.com/bci/dotnet-sdk:10.0.15 by digest, so that a rebuild starts from the same image
FROM registry.suse.com/bci/dotnet-sdk@sha256:ca5c90e106ae7a211de12e02a7ac0a15f6e713df4c349261bdaec57386f8609f AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ./Directory.*.props .
COPY ./src ./src
RUN dotnet restore "src/WebApi/WebApi.csproj"
RUN dotnet build "src/WebApi/WebApi.csproj" --no-restore -c "$BUILD_CONFIGURATION"

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
RUN dotnet publish "src/WebApi/WebApi.csproj" --no-build -c "$BUILD_CONFIGURATION" -o /app/publish /p:UseAppHost=false

# names registry.suse.com/bci/python:3.14 by digest, so that a rebuild starts from the same image
FROM registry.suse.com/bci/python@sha256:5ee77207d55d42d760ade2f24418dc01c216f2bfde0c5ce14977137d4f59dd2e AS otel-fetch
ARG OTEL_VERSION=1.20.0
WORKDIR /tmp
ADD --chmod=644 \
    https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation/releases/download/v${OTEL_VERSION}/checksums.txt \
    checksums.txt
ADD https://github.com/open-telemetry/opentelemetry-dotnet-instrumentation/releases/download/v${OTEL_VERSION}/opentelemetry-dotnet-instrumentation-linux-glibc-x64.zip \
    otel.zip
RUN awk \
    '/opentelemetry-dotnet-instrumentation-linux-glibc-x64\.zip$/ { \
        print $1 "  otel.zip" \
    }' checksums.txt | \
    sha256sum -c -
RUN python3 -c 'import zipfile; zipfile.ZipFile("otel.zip").extractall("/otel-ai")' && \
    rm -f otel.zip checksums.txt

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY --from=otel-fetch /otel-ai/linux-x64/OpenTelemetry.AutoInstrumentation.Native.so /otel-ai/linux-x64/
COPY --from=otel-fetch /otel-ai/net/*.* /otel-ai/net/
COPY --from=otel-fetch /otel-ai/net/net10.0 /otel-ai/net/net10.0/
USER root
RUN chown -R "$APP_UID":"$APP_UID" /otel-ai && \
    chmod -R 755 /otel-ai
USER $APP_UID
ENV OTEL_DOTNET_AUTO_HOME=/otel-ai \
    CORECLR_ENABLE_PROFILING=1 \
    CORECLR_PROFILER={918728DD-259F-4A6A-AC2B-B85E1B658318} \
    CORECLR_PROFILER_PATH=/otel-ai/linux-x64/OpenTelemetry.AutoInstrumentation.Native.so \
    DOTNET_STARTUP_HOOKS=/otel-ai/net/OpenTelemetry.AutoInstrumentation.StartupHook.dll \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_NOLOGO=1
ENTRYPOINT ["dotnet", "Devpro.TerraformBackend.WebApi.dll"]
