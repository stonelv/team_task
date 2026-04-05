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

## 快速开始

### 方式一：Docker Compose 启动（推荐）

#### 前置要求
- Docker
- Docker Compose

#### 启动步骤
1. 克隆项目到本地
2. 进入项目根目录
3. 启动服务
   ```bash
   docker-compose up --build
   ```
4. 访问应用
   - 前端地址：http://localhost:3000
   - 后端地址：http://localhost:5012

### 方式二：本地直接启动

#### 前置要求
- .NET SDK 8.0 或更高版本
- Node.js 18 或更高版本
- npm 或 yarn

#### 一键启动（推荐）

##### macOS/Linux
```bash
chmod +x start.sh
./start.sh
```

##### Windows
```bash
# 手动启动后端
cd TeamTaskApp.API
dotnet run

# 手动启动前端（新终端）
cd TeamTaskApp.Frontend
npm install
npm run dev
```

#### 手动启动

##### 启动后端
```bash
cd TeamTaskApp.API
dotnet run
```
后端将运行在 `http://localhost:5012`

##### 启动前端
```bash
cd TeamTaskApp.Frontend
npm install
npm run dev
```
前端将运行在 `http://localhost:3000`

## 项目结构

```
Team_Task_2/
├── TeamTaskApp.API/          # 后端项目
│   ├── Controllers/          # API 控制器
│   ├── Data/                 # 数据库上下文
│   ├── Models/               # 数据模型
│   ├── DTOs/                 # 数据传输对象
│   ├── Services/             # 业务服务
│   ├── Dockerfile            # 后端 Dockerfile
│   └── Program.cs            # 应用入口
├── TeamTaskApp.Frontend/     # 前端项目
│   ├── src/
│   │   ├── views/            # 页面组件
│   │   ├── stores/           # 状态管理
│   │   ├── router/           # 路由配置
│   │   ├── App.vue           # 根组件
│   │   └── main.js           # 应用入口
│   ├── Dockerfile            # 前端 Dockerfile
│   ├── nginx.conf            # Nginx 配置文件
│   └── package.json
├── docker-compose.yml        # Docker Compose 配置文件
├── .env.example              # 环境变量模板文件
├── start.sh                  # 一键启动脚本
└── README.md                 # 项目说明文档
```

## 环境变量配置

项目提供了 `.env.example` 环境变量模板文件，您可以根据需要创建并修改 `.env` 文件：

```bash
# 复制环境变量模板
cp .env.example .env

# 编辑环境变量
# 注意：在生产环境中，应使用强密码和密钥
```

## 验证步骤

### Docker 环境验证
1. 启动服务：`docker-compose up --build`
2. 等待服务启动完成（约 3-5 分钟）
3. 打开浏览器访问前端地址：http://localhost:3000
4. 尝试注册新用户并登录
5. 创建项目和任务，验证功能是否正常

### 本地环境验证
1. 启动服务：`./start.sh`
2. 等待服务启动完成（约 2-3 分钟）
3. 打开浏览器访问前端地址：http://localhost:3000
4. 尝试注册新用户并登录
5. 创建项目和任务，验证功能是否正常

## 常见问题

### Docker 相关
- **问题**：端口被占用
  **解决**：修改 docker-compose.yml 文件中的端口映射，使用未被占用的端口

- **问题**：构建失败
  **解决**：检查网络连接，确保能够拉取 Docker 镜像

### 本地环境相关
- **问题**：.NET SDK 版本不匹配
  **解决**：安装 .NET SDK 8.0 或更高版本

- **问题**：Node.js 版本不匹配
  **解决**：安装 Node.js 18 或更高版本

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

## 许可证

MIT
