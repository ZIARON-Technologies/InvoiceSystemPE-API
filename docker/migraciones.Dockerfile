# Imagen del job de migraciones: un ejecutable (bundle de EF Core) que aplica en la base las migraciones que faltan.
# Se construye desde la raíz del repositorio:
#   docker build -f docker/migraciones.Dockerfile --build-arg VERSION=0.9.0 -t crzrn.azurecr.io/isp/migraciones:0.9.0 .
# Se ejecuta con la cadena de conexión en ConnectionStrings__Default (identidad administrada, sin contraseña):
#   docker run -e ConnectionStrings__Default="..." crzrn.azurecr.io/isp/migraciones:0.9.0
# Las migraciones ya aplicadas no se repiten (EF Core lleva la cuenta en __EFMigrationsHistory).

ARG DOTNET_VERSION=11.0

FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS compilacion
ARG VERSION=0.0.0-local
ARG EF_VERSION=11.0.1
ENV MinVerVersionOverride=${VERSION}
RUN dotnet tool install --global dotnet-ef --version ${EF_VERSION}
ENV PATH="${PATH}:/root/.dotnet/tools"
WORKDIR /src

COPY InvoiceSystemPE.WebAPI/InvoiceSystemPE.WebAPI.csproj InvoiceSystemPE.WebAPI/
COPY InvoiceSystemPE.Common/InvoiceSystemPE.Common.csproj InvoiceSystemPE.Common/
COPY InvoiceSystemPE.Domain/InvoiceSystemPE.Domain.csproj InvoiceSystemPE.Domain/
COPY InvoiceSystemPE.Application/InvoiceSystemPE.Application.csproj InvoiceSystemPE.Application/
COPY InvoiceSystemPE.Infrastructure/InvoiceSystemPE.Infrastructure.csproj InvoiceSystemPE.Infrastructure/
COPY InvoiceSystemPE.Sunat/InvoiceSystemPE.Sunat.csproj InvoiceSystemPE.Sunat/
COPY InvoiceSystemPE.Documents/InvoiceSystemPE.Documents.csproj InvoiceSystemPE.Documents/
RUN dotnet restore InvoiceSystemPE.WebAPI/InvoiceSystemPE.WebAPI.csproj

COPY . .
# El contexto lo crea AppDbContextDesignTimeFactory (no arranca la API): solo necesita la cadena de conexión.
RUN dotnet ef migrations bundle --project InvoiceSystemPE.Infrastructure --startup-project InvoiceSystemPE.WebAPI \
    --configuration Release --self-contained --target-runtime linux-x64 --output /out/efbundle

FROM mcr.microsoft.com/dotnet/runtime-deps:${DOTNET_VERSION} AS final
WORKDIR /app
COPY --from=compilacion /out/efbundle .
USER $APP_UID
ENTRYPOINT ["/app/efbundle"]