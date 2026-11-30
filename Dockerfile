# Builds the Blazor WebAssembly app and serves the static files with nginx.
# Used by the Railway deployment; GitHub Pages builds in .github/workflows/pages.yml instead.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props .editorconfig ./
COPY src/AlgorithmVisualizer.Core/AlgorithmVisualizer.Core.csproj src/AlgorithmVisualizer.Core/
COPY src/AlgorithmVisualizer.Web/AlgorithmVisualizer.Web.csproj src/AlgorithmVisualizer.Web/
RUN dotnet restore src/AlgorithmVisualizer.Web
COPY src/ src/
RUN dotnet publish src/AlgorithmVisualizer.Web -c Release -o /publish --no-restore

FROM nginx:1.27-alpine
ENV PORT=8080
COPY deploy/nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /publish/wwwroot /usr/share/nginx/html
