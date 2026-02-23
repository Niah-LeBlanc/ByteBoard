# Byte-Board

Byte-Board is a modern, anonymous discussion platform inspired by classic imageboards, built for sharing files, code snippets, and technical ideas.

## 🚀 Features

- Organized boards by programming language (/c, /cpp, /cs, /css, etc.)
- Thread-based discussions
- File uploads displayed as expandable snippets
- Tag-based filtering system
- Anonymous posting with moderation tools
- Favorites / Subscriptions
- Mobile-responsive UI (TailwindCSS)

## 🏗 Architecture

- ASP.NET Core MVC
- SQL Server Database
- Repository Pattern
- RESTful Routing
- ViewModels for combined data rendering
- Session-based state management
- Role-based authentication (Admin / Moderator / User)

## 🔗 Relationships

- One-to-Many: Board → Threads
- One-to-Many: Thread → Posts
- One-to-One: Post → File
- Many-to-Many: Users ↔ Threads
- Many-to-Many: Posts ↔ Tags

## ☁ Hosting

Deployed on Microsoft Azure with SQL Database and file storage.

---

Built as a structured, scalable, and mobile-friendly discussion platform.
