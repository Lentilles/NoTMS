# Сессии через Gateway и Auth

Auth выдаёт два независимых непрозрачных токена по 32 случайных байта в кодировке Base64URL. Gateway проверяет формат Bearer-токена на защищённых маршрутах. Ожидаются 43 символа Base64URL без дополнения `=`, кодирующие 32 байта. При неверном формате Gateway возвращает `401` без обращения к Auth. Токены корректного формата Gateway передаёт по HTTPS в RPC `auth.v1.AuthService/ValidateToken`. Только из ответа Auth он формирует `ClaimsPrincipal` с идентификатором пользователя, идентификатором сессии и ролями.

| Метод и путь | Что передать | Успешный ответ |
| --- | --- | --- |
| `POST /v1/auth/register` | JSON с `firstName`, `lastName`, `email` и `password` | `202 Accepted` без тела для нового и уже занятого адреса |
| `POST /v1/auth/login` | JSON с `email` и `password` | `200` с `accessToken` и `refreshToken` |
| `GET /v1/auth/me` | `Authorization: Bearer <accessToken>` | `200` с `userId`, `sessionId` и `roles` |
| `POST /v1/auth/refresh` | `{"refreshToken":"<refreshToken>"}` | `200` с новой парой токенов |
| `POST /v1/auth/logout` | `{"refreshToken":"<refreshToken>"}` | `204`, в том числе при повторном выходе |

Для Refresh и Logout Gateway проверяет формат refresh-токена по тем же правилам, что и для Bearer. При неверном формате оба маршрута возвращают `422` без обращения к Auth.

Refresh и Logout работают по refresh-токену даже после истечения access-токена. После успешного Refresh замените оба токена на клиенте. Если Auth отклоняет refresh-токен, Gateway возвращает `400` без заголовка `WWW-Authenticate`. Повторный обмен использованного токена также отзывает текущую пару этой сессии. Logout завершает только выбранную сессию по текущему или ранее использованному refresh-токену.

Выполняйте только один Refresh одновременно для каждой сессии. Если ответ потерян, повтор запроса с уже обменянным токеном завершит сессию и потребуется новый вход.

### Как проверяется сессия

1. Auth одним запросом в PostgreSQL находит сессию по SHA-256 хешу access-токена и получает текущее состояние пользователя и его роли. При проверке учитываются SecurityStamp, блокировка и срок действия сессии.
2. Срок действия access-токена хранится в `AccessExpiresAt` и по умолчанию составляет 15 минут. Чтение его не продлевает. Если срок истёк или не указан, клиент может получить новую пару по действующему refresh-токену.
3. При ротации Auth в одной транзакции обновляет пару в `RefreshSessions` и сохраняет хеш использованного refresh-токена в `UsedRefreshTokens`. Идентификатор сессии и исходный срок действия (по умолчанию 14 дней) сохраняются. Удаление сессии каскадно удаляет историю.

Gateway по умолчанию требует аутентификацию через `FallbackPolicy`. Для публичного доступа указывайте `.AllowAnonymous()` на конкретном маршруте. В Development без токена доступны также OpenAPI, `/health` и `/alive`. Регистрация, вход, обновление и выход помечены `.AllowAnonymous()`, так как они сами принимают данные для проверки. Клиентские заголовки наподобие `X-User-Id` не используются при определении личности.

### Ограничение частоты запросов

Gateway проверяет лимиты до аутентификации и обращения к Auth. На каждый IP действует общее ограничение в 120 запросов за фиксированное минутное окно, включая проверку токенов, refresh и logout. Дополнительно за минуту разрешены 10 попыток входа и 5 попыток регистрации. При превышении лимита Gateway сразу возвращает `429` с задержкой в секундах в заголовке `Retry-After`. В Development проверки здоровья и OpenAPI исключены из лимитов.

Пороги задаются положительными целыми числами через `RateLimiting__RequestsPerMinute`, `RateLimiting__LoginsPerMinute` и `RateLimiting__RegistrationsPerMinute`. Счётчики хранятся отдельно в памяти каждого экземпляра Gateway. Адрес берётся из `RemoteIpAddress`. За обратным прокси без настройки доверенных прокси клиенты могут делить один лимит.

## Первый запуск через Aspire

Нужны .NET 11, Docker и сертификат разработки ASP.NET Core для localhost. Команды выполняются из корня репозитория в zsh.

1. При желании задайте локального пользователя в User Secrets проекта Auth. Используйте отдельный тестовый пароль длиной от шести символов с прописной и строчной латинской буквой, цифрой и специальным символом.

```zsh
auth_project=src/Services/Auth/NoTMS.Auth.WebApi
gateway_project=src/Services/Gateway/NoTMS.Gateway.WebApi
dotnet user-secrets set DevelopmentUser:Email dev@example.org --project "$auth_project"
read -rs 'login_password?Пароль тестового пользователя: '
dotnet user-secrets set DevelopmentUser:Password "$login_password" --project "$auth_project"
unset login_password
```

В Development Auth применяет миграции и один раз создаёт пользователя, если заданы оба параметра. Изменение секрета не сбрасывает пароль существующей записи. Без секции `DevelopmentUser` пользователь не создаётся.

2. Если .NET сообщает `UntrustedRoot` для локального сертификата, можно передать Gateway публичный сертификат разработки. Эта настройка действует только для подключений к Auth. При смене сертификата обновите её. Для обычной системной проверки удалите параметр `Auth:TrustedRootPem`.

```zsh
cert_dir=$(mktemp -d)
dotnet dev-certs https --export-path "$cert_dir/localhost.pem" --format PEM
dotnet user-secrets set Auth:TrustedRootPem "$(cat "$cert_dir/localhost.pem")" --project "$gateway_project"
```

3. Запустите AppHost.

```zsh
dotnet run --project src/Deploy/NoTMS.Deploy.Development.AppHost
```

В Aspire откройте Scalar для Gateway. Чтобы создать пользователя, вызовите `POST /v1/auth/register`. Имя и фамилия обязательны, каждое поле допускает до 100 символов. Пароль проверяется по правилам Identity из шага 1. Регистрация не создаёт сессию. Если адрес уже занят, данные пользователя остаются прежними. Для получения токенов выполните вход через `POST /v1/auth/login`.

```json
{
  "firstName": "Анна",
  "lastName": "Иванова",
  "email": "anna@example.org",
  "password": "<ваш тестовый пароль>"
}
```

Для входа существующего пользователя выберите `POST /v1/auth/login` и укажите email и пароль из шага 1. При обращении через curl используйте URL Gateway из Aspire и при необходимости `--cacert` с публичным сертификатом из шага 2.

```json
{
  "email": "dev@example.org",
  "password": "<ваш тестовый пароль>"
}
```

В Scalar укажите значение `accessToken` в схеме Bearer и выполните `GET /v1/auth/me`. Не используйте refresh-токен для авторизации запросов.

| Код ошибки | Причина |
| --- | --- |
| 400 | Auth отклонил refresh-токен при обновлении сессии |
| 401 | Отказ во входе или отсутствие действительного access-токена на защищённом маршруте |
| 422 | Не прошла валидация полей |
| 429 | Превышен лимит запросов |
| 500 | Внутренняя ошибка Gateway |
| 502 | Auth вернул неожиданный статус gRPC, некорректную пару токенов или неполные данные сессии |
| 503 | Auth или PostgreSQL недоступен |
| 504 | Истёк срок ожидания Auth |

При отказе во входе `POST /v1/auth/login` возвращает `401` с заголовком `WWW-Authenticate: NoTMS-Login realm="NoTMS"`. Схема приложения `NoTMS-Login` предлагает повторить POST с полями `email` и `password` в JSON. Заголовок `Authorization` для входа не используется. Защищённые маршруты запрашивают `Bearer`.

Вход с подтверждением второго фактора пока не реализован.

## Самостоятельный запуск и развёртывание

- Auth получает строку подключения `ConnectionStrings__AuthDb`. Aspire передаёт её автоматически.
- Gateway получает адрес `Auth__Address`, например `https://localhost:7094` для локального профиля. При работе через Aspire адрес определяется через service discovery. Для gRPC необходимы HTTPS и HTTP/2.
- Сроки настраиваются на стороне Auth через `Sessions__AccessLifetime` и `Sessions__RefreshLifetime`. На стороне Gateway таймаут `Auth__Timeout` по умолчанию составляет 5 секунд.
- При переходе на непрозрачные токены разверните Auth и Gateway согласованно. RPC `ValidateToken` заменяет `CheckAccess`. Миграция `OpaqueSessions` добавляет поля в таблицу `RefreshSessions`, сохраняя старые строки. Ранее выданные пары токенов не поддерживаются, потребуется повторный вход.
- Вне Development примените миграции отдельно перед запуском. Для базы с существующими таблицами Identity сначала сверьте схему с начальной миграцией.

```sh
dotnet ef database update --project src/Services/Auth/NoTMS.Auth.Infrastructure --startup-project src/Services/Auth/NoTMS.Auth.WebApi
```

## Интеграционные тесты

```sh
dotnet test tests/NoTMS.Login.IntegrationTests
```

По умолчанию тесты поднимают два сервера Kestrel с gRPC по TLS и используют SQLite в памяти. Для прогона с PostgreSQL задайте `NOTMS_TEST_POSTGRES` со строкой подключения к отдельной одноразовой базе. Тесты применяют миграции и оставляют в базе тестовые записи.
