#!/bin/bash

echo "=== 代码格式化 ==="
echo ""

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

cd "$PROJECT_ROOT"

echo "1. 格式化 .NET 后端代码..."
cd TeamTaskApp.API
dotnet format
echo "✅ 后端代码格式化完成"
cd ..

echo ""
echo "2. 格式化前端代码..."
cd TeamTaskApp.Frontend
npm run format 2>/dev/null || echo "⚠️ 未配置格式化工具，跳过"
echo "✅ 前端代码格式化完成"
cd ..

echo ""
echo "=== 代码格式化完成 ==="
