# Method reference

Every method of the `Orkosi` package 0.1.0, written from the Orkosi public API 1.12.0; `client` is an `OrkosiClient`. The arguments are the values of the route in order, then `body` (the JSON to send) and `query` (the query parameters, an `IDictionary<string, object?>`) where the route takes them, then an optional `cancellationToken`. Every method returns a `Task<JsonNode?>`: the parsed JSON answer, or null when the answer is empty.

## Account

Sign up and identity

| Method                             | Route          | What it does                                         |
| ---------------------------------- | -------------- | ---------------------------------------------------- |
| `client.Account.SignupAsync(body)` | `POST /signup` | Create an account and get an API key                 |
| `client.Account.MeAsync()`         | `GET /me`      | Who am I: workspace, plan, scopes and credit balance |

## Products

The products (apps, sites, SaaS) of the workspace

| Method                                                         | Route                                    | What it does                                                                                          |
| -------------------------------------------------------------- | ---------------------------------------- | ----------------------------------------------------------------------------------------------------- |
| `client.Products.ListProductsAsync(query)`                     | `GET /products`                          | List products                                                                                         |
| `client.Products.CreateProductAsync(body)`                     | `POST /products`                         | Create a product                                                                                      |
| `client.Products.GetProductAsync(id)`                          | `GET /products/{id}`                     | Get a product                                                                                         |
| `client.Products.UpdateProductAsync(id, body)`                 | `PATCH /products/{id}`                   | Rename, describe, pause, resume or archive a product                                                  |
| `client.Products.ArchiveProductAsync(id)`                      | `DELETE /products/{id}`                  | Archive a product (nothing is deleted)                                                                |
| `client.Products.GetProductStatusAsync(id)`                    | `GET /products/{id}/status`              | Status of a product: hosting environments, latest builds/deploys and tasks                            |
| `client.Products.GetProductAnalyticsAsync(id, query)`          | `GET /products/{id}/analytics`           | Analytics of a product: visitors, visits, pageviews, bounce rate, visit duration and the chart        |
| `client.Products.GetProductAnalyticsBreakdownAsync(id, query)` | `GET /products/{id}/analytics/breakdown` | Analytics of a product grouped by one dimension (pages, sources, countries, devices, events…)         |
| `client.Products.GetProductRevenueSourcesAsync(id, query)`     | `GET /products/{id}/revenue-sources`     | Revenue of a product by source: which channel the visitors, sign-ups, customers and revenue came from |

## Tasks

Work orders on a product; Orkosi builds them

| Method                                   | Route                     | What it does                                               |
| ---------------------------------------- | ------------------------- | ---------------------------------------------------------- |
| `client.Tasks.ListTasksAsync(query)`     | `GET /tasks`              | List tasks                                                 |
| `client.Tasks.CreateTaskAsync(body)`     | `POST /tasks`             | Create a task on a product                                 |
| `client.Tasks.GetTaskAsync(id)`          | `GET /tasks/{id}`         | Get a task                                                 |
| `client.Tasks.UpdateTaskAsync(id, body)` | `PATCH /tasks/{id}`       | Update a task                                              |
| `client.Tasks.CancelTaskAsync(id)`       | `DELETE /tasks/{id}`      | Cancel a task (status cancelled)                           |
| `client.Tasks.DecideTaskAsync(id, body)` | `POST /tasks/{id}/decide` | Approve, reject or answer a task that waits for the person |
| `client.Tasks.GetTaskReportAsync(id)`    | `GET /tasks/{id}/report`  | The task report as Markdown                                |

## Agents

| Method                                     | Route                 | What it does    |
| ------------------------------------------ | --------------------- | --------------- |
| `client.Agents.ListAgentsAsync(query)`     | `GET /agents`         | List agents     |
| `client.Agents.CreateAgentAsync(body)`     | `POST /agents`        | Create a agent  |
| `client.Agents.GetAgentAsync(id)`          | `GET /agents/{id}`    | Get a agent     |
| `client.Agents.UpdateAgentAsync(id, body)` | `PATCH /agents/{id}`  | Update a agent  |
| `client.Agents.DeleteAgentAsync(id)`       | `DELETE /agents/{id}` | Archive a agent |

## Templates

| Method                                           | Route                    | What it does       |
| ------------------------------------------------ | ------------------------ | ------------------ |
| `client.Templates.ListTemplatesAsync(query)`     | `GET /templates`         | List templates     |
| `client.Templates.CreateTemplateAsync(body)`     | `POST /templates`        | Create a template  |
| `client.Templates.GetTemplateAsync(id)`          | `GET /templates/{id}`    | Get a template     |
| `client.Templates.UpdateTemplateAsync(id, body)` | `PATCH /templates/{id}`  | Update a template  |
| `client.Templates.DeleteTemplateAsync(id)`       | `DELETE /templates/{id}` | Archive a template |

## Companies

| Method                                                  | Route                                     | What it does     |
| ------------------------------------------------------- | ----------------------------------------- | ---------------- |
| `client.Companies.ListCompaniesAsync(query)`            | `GET /companies`                          | List companies   |
| `client.Companies.CreateCompanyAsync(body)`             | `POST /companies`                         | Create a company |
| `client.Companies.GetCompanyAsync(id)`                  | `GET /companies/{id}`                     | Get a company    |
| `client.Companies.ListCompanyMembersAsync(id)`          | `GET /companies/{id}/members`             | List members     |
| `client.Companies.AddCompanyMemberAsync(id, body)`      | `POST /companies/{id}/members`            | Add a member     |
| `client.Companies.RemoveCompanyMemberAsync(id, userId)` | `DELETE /companies/{id}/members/{userId}` | Remove a member  |

## Protocols

| Method                                        | Route                      | What it does      |
| --------------------------------------------- | -------------------------- | ----------------- |
| `client.Protocols.ListProtocolsAsync(query)`  | `GET /protocols`           | List protocols    |
| `client.Protocols.CreateProtocolAsync(body)`  | `POST /protocols`          | Create a protocol |
| `client.Protocols.GetProtocolAsync(id)`       | `GET /protocols/{id}`      | Get a protocol    |
| `client.Protocols.RunProtocolAsync(id, body)` | `POST /protocols/{id}/run` | Run a protocol    |

## Runs

| Method                             | Route            | What it does     |
| ---------------------------------- | ---------------- | ---------------- |
| `client.Runs.ListRunsAsync(query)` | `GET /runs`      | List agent runs  |
| `client.Runs.GetRunAsync(id)`      | `GET /runs/{id}` | Get an agent run |

## Billing

| Method                                        | Route                        | What it does                                              |
| --------------------------------------------- | ---------------------------- | --------------------------------------------------------- |
| `client.Billing.CostsAsync()`                 | `GET /costs`                 | Spend summary of the workspace                            |
| `client.Billing.GetCreditsAsync()`            | `GET /credits`               | Credit balance of the workspace                           |
| `client.Billing.GetCreditsLedgerAsync(query)` | `GET /credits/ledger`        | Credit charges of the last days, per task                 |
| `client.Billing.CreatePaymentLinkAsync(body)` | `POST /billing/payment-link` | A payment link for the person: the plan, or a credit pack |

## Workspace

The actions of the Orkosi assistant, for an assistant you bring

| Method                                               | Route                      | What it does                                             |
| ---------------------------------------------------- | -------------------------- | -------------------------------------------------------- |
| `client.Workspace.ListActionsAsync()`                | `GET /actions`             | The actions of the Orkosi assistant this key can run     |
| `client.Workspace.RunActionAsync(name, body)`        | `POST /actions/{name}`     | Run one action of the Orkosi assistant for the workspace |
| `client.Workspace.DecideConfirmationAsync(id, body)` | `POST /confirmations/{id}` | Send the answer of the person to a proposed change       |

## Tools

Free utilities that run without credits: SEO, text, data, developer, business

| Method                                             | Route                    | What it does                                             |
| -------------------------------------------------- | ------------------------ | -------------------------------------------------------- |
| `client.Tools.ListFreeToolsAsync(query)`           | `GET /tools`             | The free tools an agent can run, with their input schema |
| `client.Tools.RunFreeToolAsync(slug, body, query)` | `POST /tools/{slug}/run` | Run one free tool                                        |

## Social

Social publishing: write, schedule and publish posts on the connected accounts

| Method                                           | Route                             | What it does                                                                     |
| ------------------------------------------------ | --------------------------------- | -------------------------------------------------------------------------------- |
| `client.Social.ListSocialAccountsAsync()`        | `GET /social/accounts`            | The social accounts connected to the workspace                                   |
| `client.Social.ListSocialPlatformsAsync()`       | `GET /social/platforms`           | Every network a post can go to and what a post may contain on it                 |
| `client.Social.GetSocialCapabilitiesAsync()`     | `GET /social/capabilities`        | Which networks take a first comment or a thread, and the limits of a thread part |
| `client.Social.ListSocialPostsAsync(query)`      | `GET /social/posts`               | The posts of the workspace, newest first                                         |
| `client.Social.CreateSocialPostAsync(body)`      | `POST /social/posts`              | Create a post: a draft, a scheduled post, or published now                       |
| `client.Social.GetSocialPostAsync(id)`           | `GET /social/posts/{id}`          | One post with its outcome on each network                                        |
| `client.Social.UpdateSocialPostAsync(id, body)`  | `PATCH /social/posts/{id}`        | Edit or (re)schedule a draft, scheduled or failed post                           |
| `client.Social.DeleteSocialPostAsync(id)`        | `DELETE /social/posts/{id}`       | Remove a post from the workspace                                                 |
| `client.Social.PublishSocialPostAsync(id)`       | `POST /social/posts/{id}/publish` | Publish a post now                                                               |
| `client.Social.CancelSocialPostAsync(id)`        | `POST /social/posts/{id}/cancel`  | Cancel a draft, scheduled or failed post                                         |
| `client.Social.GetSocialPostMetricsAsync(id)`    | `GET /social/posts/{id}/metrics`  | What the networks report for a published post                                    |
| `client.Social.GetSocialAnalyticsAsync(query)`   | `GET /social/analytics`           | Followers and reach per account, and the posts that did best                     |
| `client.Social.CreateConnectHandoverAsync(body)` | `POST /connect/handover`          | A link the person opens to connect a social account, an ad account or an app     |
| `client.Social.ListConnectLinksAsync(query)`     | `GET /connect/links`              | The newest connect links of the workspace                                        |
| `client.Social.CreateConnectLinkAsync(body)`     | `POST /connect/links`             | Make a single-use link where one of your users connects a social account         |
| `client.Social.GetConnectLinkAsync(id)`          | `GET /connect/links/{id}`         | One connect link: its state, and the connected account once it completed         |
| `client.Social.RevokeConnectLinkAsync(id)`       | `DELETE /connect/links/{id}`      | Revoke a connect link that has not finished                                      |

## Ads

Ads: campaigns, ad sets, ads and creatives, put live on Meta

| Method                                            | Route                                       | What it does                                                                     |
| ------------------------------------------------- | ------------------------------------------- | -------------------------------------------------------------------------------- |
| `client.Ads.ListAdAccountsAsync()`                | `GET /ads/accounts`                         | The ad accounts a campaign can run on                                            |
| `client.Ads.ListAdObjectivesAsync()`              | `GET /ads/objectives`                       | The objectives a campaign can have                                               |
| `client.Ads.SearchAdTargetingAsync(query)`        | `GET /ads/targeting/search`                 | Find interests or places to target                                               |
| `client.Ads.ListAdCampaignsAsync(query)`          | `GET /ads/campaigns`                        | The campaigns of the workspace, newest first                                     |
| `client.Ads.CreateAdCampaignAsync(body)`          | `POST /ads/campaigns`                       | Create a campaign as a draft                                                     |
| `client.Ads.GetAdCampaignAsync(id)`               | `GET /ads/campaigns/{id}`                   | One campaign with its ad sets and ads                                            |
| `client.Ads.UpdateAdCampaignAsync(id, body)`      | `PATCH /ads/campaigns/{id}`                 | Change a campaign                                                                |
| `client.Ads.DeleteAdCampaignAsync(id)`            | `DELETE /ads/campaigns/{id}`                | Remove a campaign                                                                |
| `client.Ads.PublishAdCampaignAsync(id, body)`     | `POST /ads/campaigns/{id}/publish`          | Put a campaign live on Meta: real spend starts                                   |
| `client.Ads.PauseAdCampaignAsync(id)`             | `POST /ads/campaigns/{id}/pause`            | Pause a live campaign: the spend stops                                           |
| `client.Ads.ResumeAdCampaignAsync(id, body)`      | `POST /ads/campaigns/{id}/resume`           | Resume a paused campaign: the spend starts again                                 |
| `client.Ads.GetAdCampaignMetricsAsync(id, query)` | `GET /ads/campaigns/{id}/metrics`           | Impressions, reach, clicks, conversions and spend of a campaign                  |
| `client.Ads.ListAdSetsAsync(id)`                  | `GET /ads/campaigns/{id}/adsets`            | The ad sets of a campaign                                                        |
| `client.Ads.CreateAdSetAsync(id, body)`           | `POST /ads/campaigns/{id}/adsets`           | Add an ad set: an audience and its budget                                        |
| `client.Ads.UpdateAdSetAsync(id, setId, body)`    | `PATCH /ads/campaigns/{id}/adsets/{setId}`  | Change an ad set                                                                 |
| `client.Ads.DeleteAdSetAsync(id, setId)`          | `DELETE /ads/campaigns/{id}/adsets/{setId}` | Remove an ad set                                                                 |
| `client.Ads.ListAdsAsync(id)`                     | `GET /ads/campaigns/{id}/ads`               | The ads of a campaign                                                            |
| `client.Ads.CreateAdAsync(id, body)`              | `POST /ads/campaigns/{id}/ads`              | Add an ad: a creative shown to an ad set                                         |
| `client.Ads.UpdateAdAsync(id, adId, body)`        | `PATCH /ads/campaigns/{id}/ads/{adId}`      | Change an ad                                                                     |
| `client.Ads.DeleteAdAsync(id, adId)`              | `DELETE /ads/campaigns/{id}/ads/{adId}`     | Remove an ad                                                                     |
| `client.Ads.ListAdCreativesAsync(query)`          | `GET /ads/creatives`                        | The creatives of the workspace: the text and picture of an ad                    |
| `client.Ads.CreateAdCreativeAsync(body)`          | `POST /ads/creatives`                       | Add a creative from text and a picture or video you already have                 |
| `client.Ads.GetAdCreativeAsync(id)`               | `GET /ads/creatives/{id}`                   | One creative                                                                     |
| `client.Ads.UpdateAdCreativeAsync(id, body)`      | `PATCH /ads/creatives/{id}`                 | Change a creative                                                                |
| `client.Ads.DeleteAdCreativeAsync(id)`            | `DELETE /ads/creatives/{id}`                | Remove a creative                                                                |
| `client.Ads.GetAdsOverviewAsync(query)`           | `GET /ads/metrics/overview`                 | Every campaign added up: totals, the daily series and the campaigns              |
| `client.Ads.GetAdsBudgetAsync(query)`             | `GET /ads/budget`                           | Pacing per campaign: budget, spent, share of the cap, projected spend and alerts |

## Radar

Brand radar: what is said about a business on the web, Reddit, X and elsewhere, which mentions are harmful, and who is behind each website

| Method                                                | Route                               | What it does                                                    |
| ----------------------------------------------------- | ----------------------------------- | --------------------------------------------------------------- |
| `client.Radar.GetBrandRadarAsync(query)`              | `GET /radar`                        | The brand radar of one product                                  |
| `client.Radar.SaveBrandRadarMonitorAsync(body)`       | `PUT /radar/monitor`                | Set the brand radar up for a product, or change what it watches |
| `client.Radar.ListBrandRadarMonitorsAsync()`          | `GET /radar/monitors`               | Every monitor of the workspace                                  |
| `client.Radar.GetBrandRadarMonitorAsync(id)`          | `GET /radar/monitors/{id}`          | One monitor: figures, last scans, the watched website           |
| `client.Radar.ListBrandRadarScansAsync(id)`           | `GET /radar/monitors/{id}/scans`    | The last scans of a monitor                                     |
| `client.Radar.StartBrandRadarScanAsync(id)`           | `POST /radar/monitors/{id}/scans`   | Start a scan now                                                |
| `client.Radar.ListBrandRadarMentionsAsync(id, query)` | `GET /radar/monitors/{id}/mentions` | The mentions a monitor holds                                    |
| `client.Radar.GetBrandRadarOwnSiteAsync(id, query)`   | `GET /radar/monitors/{id}/site`     | What the watched website shows to the outside                   |
| `client.Radar.GetBrandRadarMentionAsync(id, query)`   | `GET /radar/mentions/{id}`          | One mention with what is known about its website                |
| `client.Radar.UpdateBrandRadarMentionAsync(id, body)` | `PATCH /radar/mentions/{id}`        | Mark a mention reviewed, dismissed or new again                 |
| `client.Radar.CreateBrandRadarMentionTaskAsync(id)`   | `POST /radar/mentions/{id}/task`    | Hand a mention to the product’s agents as a task                |

## Bookings

The appointment book of a product: services, team, free times, appointments and clients

| Method                                                           | Route                                     | What it does                                                           |
| ---------------------------------------------------------------- | ----------------------------------------- | ---------------------------------------------------------------------- |
| `client.Bookings.ListBookingServicesAsync(query)`                | `GET /bookings/services`                  | The services that can be booked                                        |
| `client.Bookings.ListBookingStaffAsync(query)`                   | `GET /bookings/staff`                     | The team members that can be given an appointment                      |
| `client.Bookings.GetBookingAvailabilityAsync(query)`             | `GET /bookings/availability`              | The free times of a service, day by day                                |
| `client.Bookings.ListBookingAppointmentsAsync(query)`            | `GET /bookings/appointments`              | The appointments, by start time                                        |
| `client.Bookings.CreateBookingAppointmentAsync(body, query)`     | `POST /bookings/appointments`             | Book a client into a free time                                         |
| `client.Bookings.GetBookingAppointmentAsync(id, query)`          | `GET /bookings/appointments/{id}`         | One appointment, by its id or its reference code                       |
| `client.Bookings.UpdateBookingAppointmentAsync(id, body, query)` | `PATCH /bookings/appointments/{id}`       | Move an appointment, hand it to someone else, mark it or edit its note |
| `client.Bookings.CancelBookingAppointmentAsync(id, body, query)` | `POST /bookings/appointments/{id}/cancel` | Cancel an appointment                                                  |
| `client.Bookings.ListBookingClientsAsync(query)`                 | `GET /bookings/clients`                   | The clients of the business, by name                                   |

## Mcp

Model Context Protocol transport

| Method                                        | Route                 | What it does                                                                 |
| --------------------------------------------- | --------------------- | ---------------------------------------------------------------------------- |
| `client.Mcp.McpInfoAsync()`                   | `GET /mcp`            | Transport note: this server answers POST only (no server-sent events)        |
| `client.Mcp.McpAsync(body)`                   | `POST /mcp`           | Model Context Protocol endpoint (Streamable HTTP, stateless)                 |
| `client.Mcp.McpDirectoryInfoAsync(profile)`   | `GET /mcp/{profile}`  | Transport note: this address answers POST only (no server-sent events)       |
| `client.Mcp.McpDirectoryAsync(profile, body)` | `POST /mcp/{profile}` | The same endpoint with the reduced tool list an assistant directory is given |

## Meta

| Method                       | Route               | What it does  |
| ---------------------------- | ------------------- | ------------- |
| `client.Meta.OpenapiAsync()` | `GET /openapi.json` | This document |
| `client.Meta.HealthAsync()`  | `GET /health`       | API health    |
