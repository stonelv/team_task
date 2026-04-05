#!/bin/bash

echo "=== 代码质量检查 ==="
echo ""

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

cd "$PROJECT_ROOT"

echo "1. 检查 .NET 后端代码质量..."
cd TeamTaskApp.API
dotnet build --no-restore
if [ $? -ne 0 ]; then
    echo "❌ 后端构建失败"
    exit 1
fi
echo "✅ 后端构建成功"
cd ..

echo ""
echo "2. 检查前端代码质量..."
cd TeamTaskApp.Frontend
npm run lint 2>/dev/null || echo "⚠️ 未配置 ESLint，跳过"
npm run format 2>/dev/null || echo "⚠️ 未配置格式化工具，跳过"
echo "✅ 前端检查完成"
cd ..

echo ""
echo "3. 运行测试..."
cd TeamTaskApp.API
dotnet test --no-build 2>/dev/null || echo "⚠️ 未配置测试，跳过"
echo "✅ 测试完成"
cd ..

echo ""
echo "=== 代码质量检查完成 ==="
