# Interest paid

A query slice `GetInterestByAccountMonth` in Reporting, through `ILedgerQueries`. Accounts are shown by display name. Scope is category and account, with an optional owner filter.

Interest is a system category. Rules assign it, so it stays out of normal spending totals and remains reportable.

Page, when the slice exists:

- **Headline.** Net interest for the period, the monthly average, and which account carries most of it.
- **Month table.** One row per month, one column per account (net of rebates), a Total column and a totals row. Tax-year totals use `TaxYear` (March to February). A missing statement shows **not filed**. A month before the account existed shows **n/a**.
- **Insight bullets.** Short lines under the table: this tax year against the last, the highest month per account, rebate changes, and gaps in the data. The wording is generated from the viewer's own figures. This spec does not record a real rebate history.
- **Expand.** Charged, rebate and received columns, and a trend chart, stay hidden until expanded. Fees are a second view, off by default.
- Clicking a net cell lists that account-month's interest transactions.
- Excel export includes the visible table, plus the detail columns when they are expanded.
