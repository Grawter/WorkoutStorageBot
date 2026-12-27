# Сборка
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build

WORKDIR /src

# Необязательно, кэш сборки
COPY WorkoutStorageBot/WorkoutStorageBot.csproj WorkoutStorageBot/
COPY WorkoutStorageModels/WorkoutStorageModels.csproj WorkoutStorageModels/

RUN dotnet restore WorkoutStorageBot/WorkoutStorageBot.csproj

COPY . .

WORKDIR /src/WorkoutStorageBot

RUN dotnet publish -c Release -o /app/publish --no-restore

# Запуск
FROM mcr.microsoft.com/dotnet/runtime:11.0

WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "WorkoutStorageBot.dll"]