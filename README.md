# 团队任务与工时管理系统

一个全栈的团队任务与工时管理应用，使用 ASP.NET Core WebAPI + Vue3 + SQLite 开发。

## 功能特性

### 用户管理
- 用户注册、登录、退出
- JWT 认证授权

### 项目管理
- 项目增删改查
- 成员邀请/移除
- 角色管理（Owner/Member）

### 任务管理
- 任务创建、编辑、删除
- 任务指派
- 状态管理（待办/进行中/已完成）
- 优先级设置
- 截止日期
- 评论功能

### 全局搜索与筛选
- 跨项目、任务的全局搜索
- 按状态、优先级筛选任务

### 操作日志
- 记录所有用户操作
- 按类型、实体类型筛选

## 技术栈

### 后端
- ASP.NET Core WebAPI
- Entity Framework Core
- SQLite 数据库
- JWT 认证

### 前端
- Vue 3
- Vite
- Pinia（状态管理）
- Vue Router（路由管理）
- Axios（HTTP 客户端）

### DevOps
- Docker & Docker Compose
- 自动化代码质量检查
- 统一的开发环境配置

## 快速开始（10分钟内跑通）

### 前置要求

#### 方式一：Docker 环境（推荐，零配置）
- Docker Desktop 4.0+
- 无需安装 .NET SDK 或 Node.js

#### 方式二：本地环境
- .NET SDK 8.0 或更高版本
- Node.js 18 或更高版本
- npm 或 yarn

### 方式一：Docker 一键启动（推荐）

#### 1. 克隆项目
```bash
git clone <repository-url>
cd Team_Task
```

#### 2. 配置环境变量
```bash
cp .env.example .env
# 根据需要修改 .env 文件
```

#### 3. 启动服务
```bash
# 构建并启动所有服务
docker-compose up -d

# 查看服务状态
docker-compose ps

# 查看日志
docker-compose logs -f
```

#### 4. 访问应用
- 前端：http://localhost:3000
- 后端：http://localhost:5000

#### 5. 停止服务
```bash
docker-compose down
```

### 方式二：本地环境启动

#### 1. 克隆项目
```bash
git clone <repository-url>
cd Team_Task
```

#### 2. 初始化项目
```bash
# 运行初始化脚本
./scripts/setup.sh
```

#### 3. 一键启动
```bash
chmod +x start.sh
./start.sh
```

#### 4. 访问应用
- 前端：http://localhost:3000
- 后端：http://localhost:5012

### 方式三：手动启动

#### 启动后端
```bash
cd TeamTaskApp.API
dotnet run
```
后端将运行在 `http://localhost:5000`

#### 启动前端
```bash
cd TeamTaskApp.Frontend
npm install
npm run dev
```
前端将运行在 `http://localhost:3000`

## 开发流程

### 代码质量检查

项目包含自动化代码质量检查脚本：

```bash
# 运行完整的代码质量检查
./scripts/quality-check.sh

# 格式化代码
./scripts/format.sh
```

### 环境变量配置

项目使用环境变量管理配置，模板文件为 `.env.example`：

```bash
# 复制模板
cp .env.example .env

# 编辑配置
vim .env
```

主要配置项：
- `ConnectionStrings__DefaultConnection`：数据库连接字符串
- `Jwt__Key`：JWT 密钥（生产环境请使用强密钥）
- `VITE_API_BASE_URL`：前端 API 基础地址
- `ASPNETCORE_ENVIRONMENT`：环境模式

### Docker 开发环境

项目提供完整的 Docker 开发环境配置：

- `docker-compose.yml`：Docker Compose 主配置
- `Dockerfile.backend`：后端镜像构建
- `Dockerfile.frontend`：前端镜像构建

常用命令：
```bash
# 构建镜像
docker-compose build

# 启动服务
docker-compose up -d

# 查看日志
docker-compose logs -f

# 进入容器
docker-compose exec backend bash
docker-compose exec frontend sh

# 停止并删除容器
docker-compose down
```

## 项目结构

```
Team_Task/
├── TeamTaskApp/              # 后端项目
│   ├── Controllers/          # API 控制器
│   ├── Data/                 # 数据库上下文
│   ├── Models/               # 数据模型
│   ├── DTOs/                 # 数据传输对象
│   ├── Services/             # 业务服务
│   └── Program.cs            # 应用入口
├── TeamTaskApp.Frontend/     # 前端项目
│   ├── src/
│   │   ├── views/            # 页面组件
│   │   ├── stores/           # 状态管理
│   │   ├── router/           # 路由配置
│   │   ├── App.vue           # 根组件
│   │   └── main.js           # 应用入口
│   └── package.json
├── scripts/                   # 开发脚本
│   ├── setup.sh              # 项目初始化
│   ├── quality-check.sh      # 代码质量检查
│   └── format.sh             # 代码格式化
├── docker-compose.yml         # Docker Compose 配置
├── Dockerfile.backend         # 后端 Dockerfile
├── Dockerfile.frontend        # 前端 Dockerfile
├── .env.example               # 环境变量模板
└── start.sh                   # 本地一键启动
```

## API 文档

### 认证
- `POST /api/auth/register` - 用户注册
- `POST /api/auth/login` - 用户登录

### 项目
- `GET /api/projects` - 获取项目列表
- `GET /api/projects/{id}` - 获取项目详情
- `POST /api/projects` - 创建项目
- `PUT /api/projects/{id}` - 更新项目
- `DELETE /api/projects/{id}` - 删除项目
- `GET /api/projects/{id}/members` - 获取项目成员
- `POST /api/projects/{id}/members` - 添加项目成员
- `PUT /api/projects/{id}/members/{memberId}` - 更新成员角色
- `DELETE /api/projects/{id}/members/{memberId}` - 移除项目成员

### 任务
- `GET /api/tasks` - 获取所有任务
- `GET /api/tasks/{id}` - 获取任务详情
- `POST /api/projects/{projectId}/tasks` - 创建任务
- `PUT /api/tasks/{id}` - 更新任务
- `DELETE /api/tasks/{id}` - 删除任务
- `GET /api/tasks/{id}/comments` - 获取任务评论
- `POST /api/tasks/{id}/comments` - 添加任务评论

### 日志
- `GET /api/logs` - 获取操作日志

### 搜索
- `GET /api/search` - 全局搜索

## 验证步骤

### 1. 验证 Docker 环境
```bash
# 确保 Docker 运行正常
docker --version
docker-compose --version

# 构建并启动服务
docker-compose up -d

# 检查服务状态
docker-compose ps
# 应该显示 backend 和 frontend 服务状态为 Up
```

### 2. 验证本地环境
```bash
# 检查 .NET SDK
dotnet --version
# 应该显示 8.0.x 或更高

# 检查 Node.js
node --version
# 应该显示 18.x.x

# 检查 npm
npm --version
```

### 3. 验证应用功能
- 访问 http://localhost:3000 查看前端是否正常加载
- 访问 http://localhost:5000/health 查看后端健康状态
- 尝试注册新用户并登录
- 创建项目和任务

## 故障排除

### Docker 相关问题
- 端口冲突：修改 `docker-compose.yml` 中的端口映射
- 镜像构建失败：检查网络连接和 Docker 版本
- 服务启动慢：增加 `docker-compose.yml` 中的健康检查超时时间

### 本地环境问题
- .NET SDK 版本不匹配：安装 8.0 版本
- Node.js 版本不匹配：安装 18 版本
- 依赖安装失败：清除缓存后重试

## 许可证

MIT
