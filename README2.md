# 团队任务与工时管理系统

一个全栈团队任务管理应用，基于 ASP.NET Core WebAPI + SQLite 后端和 Vue3 + Vite 前端。

## 功能特性

- ✅ 用户注册/登录/退出
- ✅ 项目管理（增删改查、成员邀请/移除、角色权限：Owner/Member）
- ✅ 任务管理（创建、指派、状态管理、优先级、截止日期、评论）
- ✅ 全局搜索与筛选
- ✅ 操作日志记录

## 技术栈

### 后端
- ASP.NET Core WebAPI (.NET 10)
- Entity Framework Core
- SQLite 数据库
- JWT 身份认证
- BCrypt 密码哈希

### 前端
- Vue 3 (Composition API)
- Vite 构建工具
- TypeScript
- Pinia 状态管理
- Vue Router
- Element Plus UI 组件库
- Axios HTTP 客户端

## 快速启动

### 1. 启动后端服务

```bash
cd backend
dotnet run
```

后端服务将在 `http://localhost:5249` 启动。

### 2. 启动前端服务

```bash
cd frontend
npm install
npm run dev
```

前端开发服务器将在 `http://localhost:5174` 启动。

### 3. 访问应用

打开浏览器访问 `http://localhost:5174` 即可使用应用。

## 开发说明

### 后端项目结构
- `Controllers/` - API 控制器
- `Models/` - 数据库实体和枚举
- `DTOs/` - 数据传输对象
- `Data/` - 数据库上下文
- `Services/` - 业务服务

### 前端项目结构
- `src/views/` - 页面组件
- `src/components/` - 通用组件
- `src/stores/` - Pinia 状态管理
- `src/services/` - API 服务
- `src/router/` - 路由配置

## 数据库

应用使用 SQLite 数据库，数据库文件将在首次运行时自动创建在 `backend/TeamTask.db`。

## API 文档

后端启动后，可以通过 Swagger UI 查看 API 文档：
`http://localhost:5249/swagger`
