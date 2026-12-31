# Imagen de la Worker (InvoiceSystemPE.Worker): emisión, reintentos y correos en segundo plano.
# Se construye desde la raíz del repositorio:
#   docker build -f docker/worker.Dockerfile --build-arg VERSION=0.9.0 -t crzrn.azurecr.io/isp/worker:0.9.0 .
# VERSION la calcula el flujo de GitHub a partir de la etiqueta de Git (la imagen no lleva .git para MinVer).

ARG DOTNET_VERSION=11.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS compilacion
ARG VERSION=0.0.0-local
# MSBuild toma las variables de entorno como propiedades: MinVer usa esta versión en vez de leer Git.
ENV MinVerVersionOverride=${VERSION}
WORKDIR /src

# Primero solo los proyectos, para reutilizar la capa de paquetes mientras no cambien.
COPY InvoiceSystemPE.Worker/InvoiceSystemPE.Worker.csproj InvoiceSystemPE.Worker/
COPY InvoiceSystemPE.Common/InvoiceSystemPE.Common.csproj InvoiceSystemPE.Common/
COPY InvoiceSystemPE.Domain/InvoiceSystemPE.Domain.csproj InvoiceSystemPE.Domain/
COPY InvoiceSystemPE.Application/InvoiceSystemPE.Application.csproj InvoiceSystemPE.Application/
COPY InvoiceSystemPE.Infrastructure/InvoiceSystemPE.Infrastructure.csproj InvoiceSystemPE.Infrastructure/
COPY InvoiceSystemPE.Sunat/InvoiceSystemPE.Sunat.csproj InvoiceSystemPE.Sunat/
COPY InvoiceSystemPE.Documents/InvoiceSystemPE.Documents.csproj InvoiceSystemPE.Documents/
RUN dotnet restore InvoiceSystemPE.Worker/InvoiceSystemPE.Worker.csproj

COPY . .
RUN dotnet publish InvoiceSystemPE.Worker/InvoiceSystemPE.Worker.csproj -c Release --no-restore -o /app -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
COPY --from=compilacion /app .
# Usuario sin privilegios que traen las imágenes de .NET.
USER $APP_UID
ENTRYPOINT ["dotnet", "InvoiceSystemPE.Worker.dll"]