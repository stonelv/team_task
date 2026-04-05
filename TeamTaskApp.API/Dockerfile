# 使用 .NET SDK 10.0 作为构建环境
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

# 复制项目文件
COPY . .

# 恢复依赖
RUN dotnet restore

# 构建项目
RUN dotnet build -c Release -o /app/build

# 发布项目
RUN dotnet publish -c Release -o /app/publish

# 使用 .NET 运行时作为最终环境
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# 复制发布文件
COPY --from=build /app/publish .

# 暴露端口
EXPOSE 80

# 设置环境变量
ENV ASPNETCORE_ENVIRONMENT=Development

# 启动应用
ENTRYPOINT ["dotnet", "TeamTaskApp.API.dll"]