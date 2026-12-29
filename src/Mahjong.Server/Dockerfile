# 麻雀 対戦サーバー(Render の Docker で動かす)。リポジトリの一番上をビルドの起点にする:
#   docker build -f src/Mahjong.Server/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY src/Mahjong.Core/ src/Mahjong.Core/
COPY src/Mahjong.Engine/ src/Mahjong.Engine/
COPY src/Mahjong.AI/ src/Mahjong.AI/
COPY src/Mahjong.Online/ src/Mahjong.Online/
COPY src/Mahjong.Server/ src/Mahjong.Server/
RUN dotnet publish src/Mahjong.Server/Mahjong.Server.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
# Render は待ち受ける番号を環境変数 PORT で渡す(Program.cs で読む)
ENV PORT=10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "Mahjong.Server.dll"]
