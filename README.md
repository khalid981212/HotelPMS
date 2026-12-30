# HotelPMS

Hotel management and direct booking platform. Each hotel runs its front desk, rates and housekeeping from its own dashboard, and guests book from a website or a mobile app.

**[Watch the video](https://drive.google.com/file/d/1hWPWwfuB5o-bVM8i82UE2CrI_e5mKRQQ/view)** · **[Read the case study](https://khalid98.com/projects/hotel-pms)**

![Hotel dashboard](docs/images/hotel-pms-3.webp)

> **This is a showcase repository.** The full source code is private. What is published here is one feature on each side: the Availability service in C#, its dashboard page in JavaScript, and the sign-in and session part of the guest app in Flutter. I can walk through the rest in an interview.

## The full platform

12 services on .NET 10. Each one has its own database, and they exchange events through RabbitMQ.

```mermaid
flowchart LR
    Web[Booking website] --> G[API Gateway - YARP]
    Dash[Hotel dashboard] --> G
    App[Flutter app] --> G
    G --> S1["Property · Identity · <b>Availability</b> · Rates"]
    G --> S2["Reservation · Payment · Front desk · Housekeeping"]
    G --> S3["Notification · Billing · Review · Guest"]
    S1 <--> R[(RabbitMQ)]
    S2 <--> R
    S3 <--> R
```

| Area | Built with |
|---|---|
| Services | ASP.NET Core, EF Core, SQL Server, Clean Architecture, CQRS |
| Messaging | RabbitMQ with Outbox and Inbox |
| Interfaces | ASP.NET Core MVC, Flutter |
| Payments | MyFatoorah, Stripe |
| Deployment | Docker Compose, Caddy |

## What is in this repository

```
src/BuildingBlocks/                   shared by all services: mediator, repositories, outbox, authentication
src/Services/AvailabilityService/     Api / Application / Domain / Infrastructure
src/Web/HotelPMS.Dashboard/           JavaScript modules: API layer and the availability calendar page
mobile/                               Flutter: network layer, session and sign-in
tests/HotelPMS.Tests/                 unit tests for the .NET parts
```

The Availability service keeps the room count for every night, holds rooms while a guest pays, and syncs with other booking channels through iCal.

## Design decisions

**A room is never sold twice.** Each room type has one row per night, and a hold is a single conditional `UPDATE` over all the nights. If the number of updated rows is not the number of nights, the whole transaction is rolled back. There is no read followed by a write, so two guests cannot both take the last room. See [InventoryDays](src/Services/AvailabilityService/AvailabilityService.Application/Common/InventoryDays.cs) and [CreateHoldCommandHandler](src/Services/AvailabilityService/AvailabilityService.Application/Features/Holds/Commands/CreateHold/CreateHoldCommandHandler.cs).

**Rooms are held for 15 minutes.** The reservation service holds the rooms and confirms them after payment. A background worker releases holds that expire. See [HoldExpiryWorker](src/Services/AvailabilityService/AvailabilityService.Api/Infrastructure/HoldExpiryWorker.cs).

**Events are not lost when RabbitMQ is down.** The event is saved in an Outbox table in the same transaction as the data, and a background service sends it. The receiver ignores duplicates using an Inbox table. See [OutboxDispatcher](src/BuildingBlocks/BuildingBlocks.Messaging/OutboxDispatcher.cs) and [RabbitMqSubscriber](src/BuildingBlocks/BuildingBlocks.Messaging/RabbitMqSubscriber.cs).

**A small mediator instead of a library.** Commands and queries go through a [Sender](src/BuildingBlocks/BuildingBlocks.Application/Messaging/Sender.cs) with logging, validation and transaction behaviors.

**The dashboard uses JavaScript modules without a framework.** One [API client](src/Web/HotelPMS.Dashboard/wwwroot/js/api/apiClient.js) handles the response envelope, the anti-forgery token, caching and retries, and it repeats reads only, never writes. Pages such as the [availability calendar](src/Web/HotelPMS.Dashboard/wwwroot/js/pages/availability.js) are built on top of it.

**The app renews an expired session once.** When several requests get a 401 together, they share a single refresh and are then repeated. A network fault during the refresh does not sign the guest out. See [AuthInterceptor](mobile/lib/core/network/auth_interceptor.dart) and its [tests](mobile/test/core/auth_interceptor_test.dart).

**The app follows Clean Architecture with Cubit.** Screens talk to use cases, and every repository call returns a [Result](mobile/lib/core/error/result.dart) with a value or a failure, so no exception reaches the screen. See [features/auth](mobile/lib/features/auth).

## Build and test

```
# .NET 10 SDK
dotnet test tests/HotelPMS.Tests

# Node.js 22
cd src/Web/HotelPMS.Dashboard && npm ci && npm test

# Flutter 3.35 or later
cd mobile && flutter pub get && flutter test
```

The tests need no database. The dashboard and app folders are parts of larger projects, so they are here to be read and tested, not to be started. Running the service itself needs SQL Server, RabbitMQ and a `Jwt:Key` in user secrets, and its inventory comes from the Property service, which is not published here.

Code comments and user messages are in Arabic, the main language of the product.

## Screenshots

| Booking website | Choosing a room |
|---|---|
| ![Booking website](docs/images/hotel-pms-0.webp) | ![Choosing a room](docs/images/hotel-pms-2.webp) |

![Guest app](docs/images/hotel-pms-5.webp)

## Author

Khalid Al-Rashid, Senior Full-Stack .NET Developer · [khalid98.com](https://khalid98.com) · [LinkedIn](https://www.linkedin.com/in/khalid-al-rashid-7820a4314/)

All rights reserved. See [LICENSE](LICENSE).
