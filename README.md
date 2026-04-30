# RideSharing Service Platform

This repository contains a phase 1-3 scaffold for an event-driven ride-sharing platform built on .NET and Dapr.

## Services included
- RiderService
- DriverService
- TripService
- LocationService
- PricingService
- NotificationService
- AnalyticsService

## Local Docker Compose
Run the services and Redis locally:

```bash
docker compose -f docker-compose.yml up --build
```

The services are exposed on:
- Rider: http://localhost:5101
- Driver: http://localhost:5102
- Trip: http://localhost:5103
- Location: http://localhost:5104
- Pricing: http://localhost:5105
- Notification: http://localhost:5106
- Analytics: http://localhost:5107
- Frontend: http://localhost:5173

## Phase 3 Frontend and Dapr
A React frontend has been added under `FrontEnd/` to operate the prototype.

Run the full local stack with Dapr sidecars and the frontend:

```bash
docker compose up --build
```

The frontend uses the backend services directly over the Docker network and is available at `http://localhost:5173`.

## Postman Test Suite
A Postman collection is included for API validation and smoke testing.

1. Open `postman/RideSharing.postman_collection.json` in Postman or the Postman extension.
2. Load the environment file `postman/RideSharing.postman_environment.json`.
3. Run the collection against the local services.

Run from the CLI using Newman:

```bash
npm install
npm run postman:test
```

Or directly with the bundled shell helper:

```bash
./postman/run-postman-tests.sh
```

## Kubernetes + Dapr
Install Dapr in your Kubernetes cluster:

```bash
dapr init -k
```

Build and push container images for the Kubernetes cluster, then deploy:

```bash
kubectl apply -k k8s/
```

The services include:
- Horizontal Pod Autoscalers (HPA) for CPU/memory scaling
- Network Policies for traffic control between services
- Ingress for external access at ridesharing.local
- ConfigMap and Secret for configuration and secrets

## Key design points
- Phase 1: MVP services, ride request, assignment, trip lifecycle, and location updates
- Phase 2: Infrastructure services for pricing, notifications, and analytics
- Phase 3: Working prototype with Dapr-driven event routing and service composition

## Notes
- Services use Dapr pub/sub topics for event-driven communication
- The solution is located in `src/RideSharing.slnx`
- Shared event contracts are defined in `src/RideSharing.Shared`
