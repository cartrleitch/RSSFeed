# RSSFeed ![Workflow Status](https://github.com/cartrleitch/RSSFeed/actions/workflows/ci.yml/badge.svg)  ![Workflow Status](https://github.com/cartrleitch/RSSFeed/actions/workflows/cd.yml/badge.svg)
RSS feed and YouTube client for storing, displaying, and managing RSS feeds and followed YouTube channels. 

## Features
- Multi-user authentication and authorization
- Subscribing to and managing RSS feeds and YouTube channels
- Dashboard for viewing RSS articles and YouTube videos
- Tags for sorting RSS articles and YouTube videos into groups
- Full user account creation and management support
- RSS article and YouTube video search and sorting
  
## Tech stack

### Frontend
- React
- CSS
- TypeScript
- HTML

### Backend
- ASP.NET Core
- C#
- Entity Framework Core
- YouTube Data API (for YouTube integration)

### Database
- PostgreSQL

### Tools
- Docker
- GitHub Actions (CI/CD)
- MSTest (backend testing)
- Vitest (frontend testing)
- GitHub

## Installation and Setup

### 1. Clone the repo
git clone https://github.com/cartrleitch/RSSFeed.git

cd RSSFeed

### 2. Setup environment variables
.env in root

| Variable | Description |
|---|---|
| POSTGRES_PASSWORD | Database password |
| DefaultConnection | DB connection string 
| YOUTUBE_API_KEY | API key for using YouTube Data API for YouTube features |
| EMAIL_HOST | Email host for sending emails for password resets and account-related purposes |
| EMAIL_USERNAME | Email that app sends emails from |
| EMAIL_PASSWORD | Password for email used to send emails from this app |
| EMAIL_FROM | What the email will show up as when sent from this app |


### 3. Docker compose up
At root run:  
docker compose up --build  

## Project Structure
RSSFeed/  
│  
├── .github/  
│   ├── workflows/  
│   │   ├── ci.yml  
│   │   └── cd.yml  
│  
├── rssfeed.client/    
│   ├── src/  
│   │   ├── Components/  
│   │   ├── HelperFunctions/  
│   │   ├── Interfaces/  
│   │   ├── TagsContext.ts  
│   │   ├── AuthContext.ts  
│   │   ├── AuthProvider.tsx  
│   │   └── App.tsx  
│   └── package.json  
│  
├── RSSFeed.Server/  
│   ├── Controllers/  
│   ├── Models/  
│   ├── Services/  
│   ├── Data/  
│   └── Program.cs  
│  
├── RSSFeed.Server.Tests/  
|  
├── docs/  
│   └── images/  
│  
└── README.md  

## Testing

### Run tests
At root run:   
dotnet test RSSFeed.Server.Tests   

## Screenshots

### Coming soon

## Planned Features

- Light and dark mode styling
- Better styling for mobile compatibility
- Better account management support
- Click to view more info about items
- Able to mark RSS items as viewed/read
- Ability to reorder group items
