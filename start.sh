#!/bin/bash

echo "=== 团队任务与工时 - 一键启动脚本 ==="
echo ""

# 检查 .NET SDK 是否安装
if ! command -v dotnet &> /dev/null
then
    echo "❌ 错误: 未找到 .NET SDK，请先安装 .NET SDK"
    exit 1
fi

# 检查 Node.js 和 npm 是否安装
if ! command -v npm &> /dev/null
then
    echo "❌ 错误: 未找到 Node.js 和 npm，请先安装 Node.js"
    exit 1
fi

echo "✅ 环境检查完成"
echo ""

# 启动后端
echo "🚀 正在启动后端服务..."
cd TeamTaskApp.API
dotnet run &
BACKEND_PID=$!
cd ..

# 等待后端启动
sleep 5

# 启动前端
echo "🚀 正在启动前端服务..."
cd TeamTaskApp.Frontend
npm install
npm run dev &
FRONTEND_PID=$!
cd ..

echo ""
echo "=== 服务启动完成 ==="
echo "📱 前端地址: http://localhost:3000"
echo "🔧 后端地址: http://localhost:5012"
echo ""
echo "按 Ctrl+C 停止所有服务"

# 等待用户中断
trap "kill $BACKEND_PID $FRONTEND_PID; echo ''; echo '🛑 服务已停止'; exit 0" INT
wait
