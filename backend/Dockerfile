FROM ubuntu:24.04 AS cpp-builder
RUN apt-get update && apt-get install -y cmake g++ git && rm -rf /var/lib/apt/lists/*
WORKDIR /src
COPY engine ./engine
RUN cmake -S engine -B engine/build -DCMAKE_BUILD_TYPE=Release && cmake --build engine/build -j

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS dotnet-builder
WORKDIR /src
COPY backend ./backend
RUN dotnet restore backend/IntelliSched.sln
RUN dotnet publish backend/src/IntelliSched.Api/IntelliSched.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=dotnet-builder /app/publish .
COPY --from=cpp-builder /src/engine/build/intellisched_engine /app/engine/intellisched_engine
ENV ASPNETCORE_URLS=http://+:5000
EXPOSE 5000
ENTRYPOINT ["dotnet", "IntelliSched.Api.dll"]
