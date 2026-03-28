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

### 工时管理
- 工时记录：关联项目/可选关联任务
- 开始/结束计时功能
- 实时计时器
- 按项目/成员/日期筛选查询（含分页）
- 按天与按成员汇总统计
- CSV 导出功能
- 权限控制：仅项目成员可见；本人可改自己的记录；项目 Owner 可查看全项目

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

### 前置要求
- .NET SDK 8.0 或更高版本
- Node.js 18 或更高版本
- npm 或 yarn

### 一键启动（推荐）

#### macOS/Linux
```bash
chmod +x start.sh
./start.sh
```

#### Windows
```bash
# 手动启动后端
cd TeamTaskApp.API
dotnet run

# 手动启动前端（新终端）
cd TeamTaskApp.Frontend
npm install
npm run dev
```

### 手动启动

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

## 项目结构

```
Team_Task_2/
├── TeamTaskApp.API/          # 后端项目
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
└── start.sh                  # 一键启动脚本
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

### 工时
- `GET /api/timeentries` - 获取工时记录列表（支持筛选和分页）
- `GET /api/timeentries/{id}` - 获取工时记录详情
- `POST /api/timeentries` - 创建工时记录
- `PUT /api/timeentries/{id}` - 更新工时记录
- `DELETE /api/timeentries/{id}` - 删除工时记录
- `POST /api/timeentries/start` - 开始计时
- `PUT /api/timeentries/{id}/end` - 结束计时
- `GET /api/timeentries/stats/daily` - 按天汇总统计
- `GET /api/timeentries/stats/member` - 按成员汇总统计
- `GET /api/timeentries/export/csv` - 导出 CSV

## 许可证

MIT
