# Антиплагиат
Бюрчиев Тимур БПИ 248 КПО ДЗ-3
## 1. Краткое описание архитектуры системы

Система состоит из трех сервисов и PostgreSQL:

1) ApiGateway
- Единая точка входа для клиента (пользователя/преподавателя)
- Принимает запросы на отправку работы и получение результатов
- Загружает файл в FileStorage.Api
- Запускает анализ в FileAnalysis.Api
- Проксирует запросы на отчеты и wordcloud в FileAnalysis.Api

2) FileStorage.Api
- Принимает файлы и сохраняет их на диск (volume filesdata)
- Возвращает fileId (идентификатор файла)
- По fileId отдает содержимое файла

3) FileAnalysis.Api
- Работает с PostgreSQL (хранит информацию о работах и отчетах)
- По запросу анализирует файл (скачивает из FileStorage.Api), определяет плагиат
- Сохраняет отчет в БД и на диск (volume reportsdata)
- Отдает отчеты по workId
- Опционально строит облако слов через QuickChart и отдает PNG

4) PostgreSQL (postgres)
- Хранит таблицы работ и отчетов
- Используется только FileAnalysis.Api

Контейнеризация и сеть:
- Все компоненты запускаются через docker compose в одной сети
- Сервисы доступны с хоста по портам:
  - ApiGateway: http://localhost:5000
  - FileStorage.Api: http://localhost:5001
  - FileAnalysis.Api: http://localhost:5002
  - PostgreSQL: localhost:5432
- Внутри docker-сети:
  - FileStorage.Api доступен как http://filestorage:8080
  - FileAnalysis.Api доступен как http://fileanalysis:8080
  - PostgreSQL доступен как postgres:5432

Хранение данных:
- pgdata: данные PostgreSQL
- filesdata: файлы, сохраненные FileStorage.Api
- reportsdata: отчеты, сохраненные FileAnalysis.Api

Алгоритм плагиата:
- Считается SHA-256 по байтам файла
- Если в БД есть более ранняя работа с тем же хешем и другим студентом, isPlagiarized = true и similarWorkId указывает на раннюю работу
- Иначе isPlagiarized = false

## 2. Пользовательские сценарии микросервисов (технические сценарии)

### 2.1 Сценарий A: отправка работы на проверку (submit + анализ + отчет)

Цель: пользователь отправляет файл и данные student/assignment, система сохраняет файл, выполняет анализ и возвращает отчет.

Шаги:

1) Клиент -> ApiGateway
- POST /works
- Content-Type: multipart/form-data
- Поля формы: student, assignment, file

2) ApiGateway -> FileStorage.Api
- POST http://filestorage:8080/files
- Content-Type: multipart/form-data
- Поле: file
- Результат: fileId и метаданные файла

3) ApiGateway -> FileAnalysis.Api
- POST http://fileanalysis:8080/works/analyze
- Content-Type: application/json
- Тело: student, assignment, fileId, originalFileName

4) FileAnalysis.Api -> FileStorage.Api
- GET http://filestorage:8080/files/{fileId}
- Результат: байты файла

5) FileAnalysis.Api (внутренняя логика)
- вычисляет SHA-256 хеш файла
- ищет в PostgreSQL более раннюю работу с таким же хешем
- формирует report (isPlagiarized, reason, similarWorkId)
- сохраняет WorkSubmission и AnalysisReport в PostgreSQL
- сохраняет report.json на диск (reportsdata)

6) FileAnalysis.Api -> ApiGateway
- возвращает AnalyzeWorkResponse (workId + report)

7) ApiGateway -> Клиент
- возвращает workId и report

Замечание про миграции:
- FileAnalysis.Api применяет миграции при старте (db.Database.Migrate()).
- При первом старте БД таблица "__EFMigrationsHistory" отсутствует, это нормально, она создается при применении первой миграции.

### 2.2 Сценарий B: получение отчетов по работе

Цель: пользователь получает список отчетов по конкретной работе.

Шаги:

1) Клиент -> ApiGateway
- GET /works/{workId}/reports

2) ApiGateway -> FileAnalysis.Api
- GET http://fileanalysis:8080/works/{workId}/reports

3) FileAnalysis.Api -> PostgreSQL
- читает записи AnalysisReport по workId
- формирует ответ со списком отчетов

4) FileAnalysis.Api -> ApiGateway -> Клиент
- возвращается JSON со списком отчетов

### 2.3 Сценарий C: облако слов (опционально, для 10 баллов)

Цель: получить PNG-изображение wordcloud для загруженной работы.

Шаги:

1) Клиент -> ApiGateway
- GET /works/{workId}/wordcloud

2) ApiGateway -> FileAnalysis.Api
- GET http://fileanalysis:8080/works/{workId}/wordcloud

3) FileAnalysis.Api -> PostgreSQL
- находит WorkSubmission по workId, достает fileId

4) FileAnalysis.Api -> FileStorage.Api
- GET http://filestorage:8080/files/{fileId}
- получает байты файла

5) FileAnalysis.Api -> QuickChart
- POST https://quickchart.io/wordcloud
- получает PNG

6) FileAnalysis.Api -> ApiGateway -> Клиент
- возвращает PNG

## Запуск

Запуск системы из корня репозитория:

```powershell
docker compose up --build
````

Полный сброс данных (PostgreSQL + файлы + отчеты) и запуск заново:

```powershell
docker compose down -v
docker compose up --build
```

## Swagger

Swagger включен, так как в docker-compose задано:  
ASPNETCORE_ENVIRONMENT: Development

Ссылки:

- ApiGateway: [http://localhost:5000/swagger](http://localhost:5000/swagger)
    
- FileStorage.Api: [http://localhost:5001/swagger](http://localhost:5001/swagger)
    
- FileAnalysis.Api: [http://localhost:5002/swagger](http://localhost:5002/swagger)
    

## Быстрый тест (Windows PowerShell)

1. Отправка работы:
    

```powershell
"hello antiplag" | Set-Content -Encoding UTF8 .\test.txt

curl.exe -X POST "http://localhost:5000/works" `
  -F "student=Timur" `
  -F "assignment=HW3" `
  -F "file=@test.txt"
```

2. Получение отчетов:
    

```powershell
curl.exe "http://localhost:5000/works/<workId>/reports"
```

3. Получение wordcloud:
    

```powershell
curl.exe -o wc.png "http://localhost:5000/works/<workId>/wordcloud"
```

или одной командой:
```powershell
"hello antiplag" | Set-Content -Encoding UTF8 .\test.txt

$json = curl.exe -s -X POST "http://localhost:5000/works" `
  -F "student=Timur" `
  -F "assignment=HW3" `
  -F "file=@test.txt"

$workId = ($json | ConvertFrom-Json).workId
$workId

curl.exe "http://localhost:5000/works/$workId/reports"
curl.exe -o wc.png "http://localhost:5000/works/$workId/wordcloud"
```
