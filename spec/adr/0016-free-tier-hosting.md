# ADR-0016: Free-tier hosting keeps Functions separate from Static Web Apps

- Status: Accepted
- Date: 2026-12-15
- Deciders: Owner
- Continues the hosting choices accepted on 2026-12-05.

## Context

The app should run on the Azure free offer: Static Web Apps for the Blazor host, Functions consumption for the isolated API, and one Azure SQL database. Static Web Apps can link a bring-your-own Functions app, but that link is a Standard-plan feature. The Free plan only hosts the static site, or a managed Functions API that Static Web Apps builds from an `api` folder. This repository's API is an isolated worker project with its own host, not that folder.

## Decision

Do not link the Functions app to Static Web Apps, and do not fold the API into Static Web Apps managed functions. `Host.Web` is a Free static site. `Host.Api` is a separate consumption (Y1) function app with a system-assigned managed identity. The browser calls the function host directly. CORS allows the Static Web Apps hostname. Azure SQL is one General Purpose serverless database with `useFreeLimit` and `freeLimitExhaustionBehavior` set to `AutoPause`. Authentication to SQL is Azure AD only. Storage for Functions uses the managed identity, not an account key in git. The plan is Linux consumption so that connection does not need an Azure Files key. Linux Consumption retires on 30 September 2028. Deploy publishes the API zip to a private blob and sets `WEBSITE_RUN_FROM_PACKAGE` to that URL. A config-zip deploy fails when storage is reached only with the managed identity.

## Consequences

Two host names. The Blazor app needs the function URL at publish time. A linked backend would be one hostname, and it would leave the free Static Web Apps plan. Managed functions would mean reshaping the isolated worker. Neither is worth the free-tier constraint.

## Revisit when

The Owner moves Static Web Apps to Standard and wants one hostname, or the free SQL offer is exhausted and AutoPause is no longer acceptable.
