#!/bin/bash

echo "=== 项目初始化 ==="
echo ""

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

cd "$PROJECT_ROOT"

echo "1. 创建环境变量文件..."
if [ ! -f ".env" ]; then
    cp .env.example .env
    echo "✅ 已创建 .env 文件"
else
    echo "⚠️ .env 文件已存在，跳过"
fi

echo ""
echo "2. 安装后端依赖..."
cd TeamTaskApp.API
dotnet restore
echo "✅ 后端依赖安装完成"
cd ..

echo ""
echo "3. 安装前端依赖..."
cd TeamTaskApp.Frontend
npm install
echo "✅ 前端依赖安装完成"
cd ..

echo ""
echo "=== 项目初始化完成 ==="
echo ""
echo "使用以下命令启动项目："
echo "  - Docker: docker-compose up -d"
echo "  - 本地: ./start.sh"
