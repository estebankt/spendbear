# Product Requirements Document - SpendBear

**How to read this:** ✅ done, 🟡 partly done, ❌ missing, – not measured or not decided in this code. Notes in *italics* say what differs. Checked against the code on 2026-12-31; update the marks in the pull request that changes them.

## Executive Summary
SpendBear is a personal finance management system that helps users track expenses, enforce budgetary discipline, and visualize spending habits through a modern, event-driven architecture.

## Vision Statement
Empower users to take control of their financial health through intelligent expense tracking and proactive budget management, delivered through a fast, reliable, and intuitive platform.

## Target Users
- **Primary**: Budget-conscious individuals aged 22-45
- **Secondary**: Digital nomads and frequent travelers needing multi-currency support
- **Tertiary**: Small business owners tracking personal vs business expenses

## Success Metrics
- – User can log a transaction in < 2 seconds. *No measurement*
- – Dashboard loads in < 500ms (cached). *No measurement, and no cache on the server*
- – 99.9% uptime for transaction logging. *Health checks exist for a monitor to watch*
- ✅ Zero lost transactions (via Outbox pattern). *Events are saved together with the change*
- 🟡 Budget alerts delivered within 30 seconds of threshold breach. *Created within seconds. The app shows them seconds after a change made in it, and otherwise within a minute*
## User Stories & Acceptance Criteria

### Epic 1: Identity & Onboarding

#### UC-01: User Registration
**As a** new user  
**I want to** register using my social account and set preferences  
**So that** my experience is personalized immediately

**Acceptance Criteria:**
- ✅ User can authenticate via Auth0 (Google, GitHub). *Which social accounts are offered is set in Auth0, not here*
- ✅ System creates local user profile on first login
- ❌ User can set default currency from 10+ options. *US dollars only. Later*
- ❌ User can choose locale (en-US, es-EC initially). *English only. Later*
- – Registration completes in < 3 seconds. *No measurement*
#### UC-02: Profile Management
**As a** registered user  
**I want to** update my notification preferences  
**So that** I only receive relevant alerts

**Acceptance Criteria:**
- 🟡 User can toggle email notifications on/off. *Kinds of alerts can be turned off. Email itself is not set up yet*
- ✅ User can set budget alert thresholds (50%, 75%, 90%, 100%). *Per budget, plus a default for new ones*
- ✅ Changes persist immediately
- ✅ Preferences apply to all future notifications
### Epic 2: Transaction Management

#### UC-03: Log a Transaction
**As a** user  
**I want to** quickly record a purchase  
**So that** I have an accurate spending record

**Acceptance Criteria:**
- ✅ Required fields: amount, category, date. *And a description*
- 🟡 Optional fields: merchant, notes, receipt photo. *Notes yes. The description holds the merchant. No receipt photos*
- – Transaction saves in < 1 second. *No measurement*
- ✅ Triggers TransactionCreatedEvent
- ✅ Updates budget status within 5 seconds. *Usually one or two*
#### UC-04: Multi-Currency Support
**As a** traveling user  
**I want to** log expenses in foreign currency  
**So that** I don't need manual calculations

**Acceptance Criteria:**
- ❌ Support 20+ major currencies. *Later*
- ❌ Auto-fetch daily exchange rates. *Later*
- 🟡 Store original amount and currency. *Every transaction has a currency, but the app only uses US dollars*
- ❌ Display in user's default currency. *Later*
- ❌ Show both amounts in transaction details. *Later*
#### UC-05: Custom Categories
**As a** user  
**I want to** create custom categories  
**So that** tracking reflects my lifestyle

**Acceptance Criteria:**
- ✅ User can create up to 50 custom categories
- ✅ Categories have name, icon, color
- ✅ Categories are user-specific
- 🟡 Can assign emoji as icon. *Icons come from the app's own set, so they fit its design*
- ✅ Categories appear in dropdown immediately
### Epic 3: Budget Management

#### UC-06: Set Monthly Limits
**As a** budget-conscious user  
**I want to** set spending limits by category  
**So that** I can control my spending

**Acceptance Criteria:**
- ✅ Set limits for any category
- 🟡 Support monthly, weekly, or custom periods. *Daily, weekly, monthly and yearly. No custom periods*
- ✅ Can set overall spending limit
- ✅ Budgets can be paused/resumed. *A paused budget still counts, but sends no alerts*
- ✅ Historical budgets preserved. *Each period stays as a row of its own*
#### UC-07: Real-Time Budget Status
**As a** user  
**I want to** see remaining budget instantly  
**So that** I can make informed decisions

**Acceptance Criteria:**
- 🟡 Dashboard shows all active budgets. *The dashboard shows the three closest to their limit, the Budgets page all*
- ✅ Visual indicators (green/yellow/red). *Also in words*
- ✅ Percentage and amount remaining
- ✅ Updates within 5 seconds of transaction
- ✅ Mobile-responsive display
#### UC-08: Threshold Alerts
**As a** user  
**I want to** receive alerts at budget thresholds  
**So that** I can stop overspending

**Acceptance Criteria:**
- ✅ Alerts at 50%, 75%, 90%, 100% (configurable). *Up to five levels, and one for going over the limit*
- ❌ Push notification within 30 seconds. *Only in the app. Later*
- ❌ Email notification within 2 minutes. *The code exists, SendGrid is not set up. Later*
- ✅ Show which budget triggered alert
- ❌ One-click to view budget details. *An alert names the budget, but does not link to it*
### Epic 4: Analytics & Insights

#### UC-09: Monthly Retrospective
**As a** user  
**I want to** review last month's spending  
**So that** I can adjust my habits

**Acceptance Criteria:**
- ✅ Breakdown by category with percentages
- ✅ Compare to previous month. *Or to the period before any other range*
- ✅ Highlight biggest changes
- ❌ Export as PDF report. *Later*
- ❌ Share summary via email. *Later*
#### UC-10: Spending Trends
**As a** user  
**I want to** see spending patterns  
**So that** I can identify problem areas

**Acceptance Criteria:**
- ❌ 30-day rolling average
- ✅ Daily/weekly/monthly views
- ✅ Interactive charts (Chart.js). *Drawn by the app itself, without Chart.js*
- 🟡 Identify peak spending days. *Visible in the daily chart, not pointed out*
- ❌ Category trend lines. *Only the change against the period before*
### Epic 5: Data Management

#### UC-11: Statement Import
**As a** user
**I want to** import bank statement transactions
**So that** I don't manually enter everything

**Acceptance Criteria:**
- ✅ Support PDF bank statement upload (max 10MB). *No scans or photos*
- ✅ AI-powered categorization using OpenAI. *The model is a setting*
- ✅ Review parsed transactions before confirming import
- ✅ Edit AI-suggested categories before confirmation. *Also date, description and amount*
- ✅ Cancel import capability (no transactions created)
- ✅ Confirmed transactions created in Spending module
- 🟡 Track import history per user. *The API lists every import. The app shows the ones that still need attention*
#### UC-12: Data Export
**As a** user  
**I want to** export my data  
**So that** I own my financial history

**Acceptance Criteria:**
- ✅ Export as CSV or JSON. *CSV for transactions, JSON for everything*
- ✅ Include all transactions
- ✅ Filterable by date range. *The CSV*
- 🟡 GDPR compliant. *Downloading and deleting work. The privacy policy still needs approval*
- – Complete export < 30 seconds. *No measurement*
## Non-Functional Requirements

### Performance
- – Page load: < 2 seconds (P95). *No measurement*
- – API response: < 200ms (P95). *No measurement*
- – Dashboard refresh: < 500ms (cached). *No measurement*
- – Support 10,000 transactions per user. *Lists are paged and totals added up in the database, but there is no load test*
### Security
- ✅ OAuth 2.0 / OIDC via Auth0
- – JWT tokens with 1-hour expiry. *Set in Auth0, not here*
- ✅ Row-level security. *Every query filters by user. PostgreSQL's own feature isn't used*
- – Encrypted data at rest. *Done by Neon, not here*
- ✅ HTTPS only. *Outside development*
### Reliability
- – 99.9% uptime (43 minutes/month). *No measurement*
- 🟡 Zero data loss guarantee. *Changes and events are saved together. Backups go as far back as the Neon plan allows*
- – Automatic backups daily. *Neon's history, depending on the plan*
- – Disaster recovery < 4 hours. *The steps and a test are in OPERATIONS.md*
### Scalability
- – Support 10,000 concurrent users. *No load test*
- – Handle 100 transactions/second. *No load test*
- 🟡 Horizontal scaling ready. *Background work is safe with several servers. Limits per customer are counted per server*
- ❌ Multi-region capable
### Usability
- ✅ Mobile-first responsive design
- 🟡 Accessibility WCAG 2.1 AA. *Built with it in mind, no complete check yet*
- ❌ Support 3 languages initially. *English only. Later*
- ❌ Offline capability (future)
## Implementation Phases

### Phase 1 (MVP - 8 weeks)
- ✅ Identity module with Auth0
- ✅ Basic transaction CRUD
- ✅ Simple budget limits
- ✅ Monthly summary view
### Phase 2 (12 weeks)
- ✅ Full budget management
- 🟡 Real-time notifications. *In the app only*
- ✅ Analytics dashboards
- ❌ Multi-currency
### Phase 3 (16 weeks)
- 🟡 Bank imports. *From PDF statements, no connection to banks*
- ❌ iOS app
- 🟡 Advanced analytics
- ❌ Social features
## Assumptions
- Users have reliable internet
- Users understand basic budgeting
- Exchange rates updated daily is sufficient
- English-first with i18n support

## Risks
- Auth0 rate limits
- PostgreSQL scaling limits
- OpenAI costs, one request per statement

## Dependencies
- Auth0 service availability
- Neon PostgreSQL
- OpenAI for reading statements
- Exchange rate API (once there are more currencies)
- SendGrid (once alerts go out by email)

## Out of Scope (v1)
- Bill payment
- Investment tracking
- Cryptocurrency support
- Family/shared accounts
- Credit score integration

## Glossary
- **Transaction**: Single expense entry
- **Budget**: Spending limit for period
- **Category**: Classification for expenses
- **Aggregate**: DDD pattern for consistency boundary
- **Outbox**: Pattern ensuring event delivery

## Revision History
- v1.0 - Initial draft (2024-11-29)
- v1.1 - Every item marked as done, partly done or missing (2026-12-31)
