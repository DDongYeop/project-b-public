# project-b 게임 서버 이미지.
# 빌드 컨텍스트는 저장소 루트 (Unity의 공유 코드·CSV를 같이 컴파일하므로):
#   docker build -f Server/Dockerfile -t projectb-server .
# 실행: docker run -p 8080:8080 -e Auth__SigningKey=... -e Database__PostgresConnectionString=... projectb-server

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# csproj가 ../../Assets/... 를 참조하므로 저장소 구조 그대로 복사한다 (.dockerignore로 필요한 것만)
COPY Server/ProjectB.Server/ProjectB.Server.csproj Server/ProjectB.Server/
RUN dotnet restore Server/ProjectB.Server/ProjectB.Server.csproj
COPY . .
RUN dotnet publish Server/ProjectB.Server/ProjectB.Server.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
# Cloud Run은 PORT(기본 8080)로 요청을 보낸다
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "ProjectB.Server.dll"]
