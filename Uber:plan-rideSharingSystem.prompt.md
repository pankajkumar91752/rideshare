## Plan: Event-Driven Ride-Sharing System

TL;DR
Design a Docker-native, event-driven ride-sharing platform using Clean Architecture and CQRS across microservices. The core services are Rider, Driver, Trip, Pricing, Location Tracking, Notification, and Analytics/Recommendation. Kafka provides event delivery, WebSockets or Kafka streaming powers real-time updates, and geo-based queries are handled by a spatial store.

Steps
1. Define the service boundaries and ownership.
   - Rider Service: rider profiles, ride requests, payment methods, ride history.
   - Driver Service: driver profiles, availability, status, vehicle data, assignment eligibility.
   - Trip Service: ride lifecycle, trip state, assignments, ride session orchestration.
   - Pricing Service: fare calculation, surge pricing, promotions, cost estimates.
   - Location Tracking Service: driver GPS ingestion, geo queries, nearest-driver search, route updates.
   - Notification Service: event-driven push notifications, SMS, email, app notifications.
   - Analytics/Recommendation Service: consumption of event stream, ML features, demand prediction, driver recommendations.

2. Choose the event model and Kafka topics.
   - Core topic events: RideRequested, DriverAssigned, RideStarted, RideCompleted.
   - Supporting topics: DriverLocationUpdated, RideCancelled, PricingCalculated, SurgeZoneUpdated, NotificationRequested.
   - Use Kafka for event delivery and decoupling; optionally use Kafka Streams or ksqlDB for materialized views and analytics.

3. Apply Clean Architecture per microservice.
   - API/Presentation layer: REST API and WebSocket endpoints.
   - Application layer: commands, queries, handlers, use cases, validators.
   - Domain layer: entities, aggregates, domain events, policies.
   - Infrastructure layer: Kafka producers/consumers, DB access, external integrations.
   - Each service owns its own database and schema.

4. Implement CQRS for command/query separation.
   - Command side: write models in Rider, Driver, Trip, Pricing services.
   - Query side: simple read models within each service or separate query projections for complex dashboards.
   - Use asynchronous event handlers to update query projections when core events occur.

5. Design service interaction flows.
   - Ride request flow: Rider Service publishes RideRequested; Trip Service consumes, reserves ride, queries Driver Service/Location Tracking for candidate drivers, publishes DriverAssigned.
   - Driver assignment flow: Driver Service verifies availability, Trip Service persists assignment, Notification Service sends alerts.
   - Ride lifecycle flow: Driver starts and completes rides; Trip Service publishes RideStarted and RideCompleted.
   - Pricing flow: Pricing Service calculates fare on RideRequested/DriverAssigned and publishes PricingCalculated for invoices or UI.

6. Build geo-based capabilities.
   - Location Tracking Service ingests driver GPS updates.
   - Store geo positions in spatial-capable datastore like PostGIS, Redis Geo, or Elasticsearch geo.
   - Support queries: nearest drivers, driver radius search, geofencing for surge zones, route bounding.

7. Add real-time streaming.
   - Use WebSocket endpoints for UI updates in Rider and Driver apps.
   - Option A: use backend services to publish Kafka events and broadcast via WebSocket gateway.
   - Option B: use Kafka consumers directly in a streaming gateway or notification hub.
   - Real-time events: driver location updates, assignment notifications, trip status changes.

8. Add analytics and recommendations.
   - Analytics Service consumes Kafka topics and produces aggregated metrics.
   - Recommendation features: driver/rider matching, surge pricing suggestions, high-demand zone prediction, ride ETA improvements.
   - Build dashboards, ML model training pipelines, and report generation.

9. Design notification flow.
   - Notification Service subscribes to events such as DriverAssigned, RideStarted, RideCompleted, RideCancelled.
   - Dispatch notifications via push/SMS/email.
   - Keep notifications idempotent by storing event IDs and delivery status.

10. Make it Docker-native.
   - Containerize each service with a lightweight .NET image.
   - Use Docker Compose for local development with Kafka, Zookeeper/Redpanda, PostgreSQL/PostGIS, Redis, and service containers.
   - Define service dependencies, volumes, and network configuration.
   - Optionally prepare Kubernetes manifests if scaling beyond Docker Compose.

Independent phases
- Phase 1: MVP
  - Build Rider, Driver, Trip, and Location Tracking services.
  - Support ride request, assignment, ride lifecycle, and simple geo-based nearest-driver matching.
  - Use Kafka for core events and a minimal React front-end for rider and driver interaction.
- Phase 2: Infrastructure
  - Add Pricing Service, Notification Service, and Analytics/Recommendation Service.
  - Harden service boundaries, add PostGIS/Redis geo support, and standardize infrastructure components.
  - Implement logging, observability, health checks, and deployment-ready Docker Compose configuration.
- Phase 3: Working Prototype
  - Add real-time WebSocket streaming, full event-driven flows, surge pricing, and in-app notifications.
  - Build a prototype UI with React for live driver location updates and trip status.
  - Validate end-to-end Kafka event flow, geo search, and cross-service integration.
- Phase 4: Production-grade polish
  - Harden resiliency, retries, idempotency, and data consistency.
  - Add enterprise-grade security, auth, compliance, and operational readiness.
  - Prepare for Kubernetes deployment and scaling.

CI/CD and testing strategy
- Keep CI/CD and testing as last cross-cutting activities after the prototype is working.
- Implement TDD for core domain logic in each service.
- Use BDD-style acceptance tests for ride flows and event-driven scenarios.
- Add regression test suites for critical scenarios including driver assignment, cancellations, and pricing.
- Add performance and stress tests for location ingestion, Kafka throughput, and trip processing.
- Automate build, test, lint, and container image creation in a pipeline.
- Include deployment validation steps, smoke tests, and infrastructure checks before release.

Relevant files
- No existing ride-sharing architecture found in the current repo; this plan is for a new system design.

Verification
1. Validate service boundaries by mapping each event to a producer and consumer.
2. Confirm Kafka topic model and event naming with one end-to-end flow: RideRequested -> DriverAssigned -> RideStarted -> RideCompleted.
3. Validate geo query design against datastore choice (PostGIS/Redis Geo) with sample queries.
4. Verify Docker Compose setup by running a minimal stack with Kafka, DB, and one service container.

Decisions
- Use core event names as provided; add supporting events for location, pricing, cancellation, and notifications.
- Keep each service independently deployable with its own database.
- Real-time streaming is supported via WebSockets backed by Kafka events.
- Analytics/recommendation is separate from the operational path and consumes the event stream.

Further Considerations
1. Decide whether to use strict event sourcing or only Kafka event logs with standard CRUD persistence. Recommended: standard CRUD plus event-driven integration unless full event sourcing is required.
2. Choose a geo datastore early: PostGIS for relational spatial queries, Redis Geo for fast nearest-neighbor, or Elasticsearch for combined geo and search.
3. Define failure handling and retry policies for Kafka consumers and cross-service command flows.
