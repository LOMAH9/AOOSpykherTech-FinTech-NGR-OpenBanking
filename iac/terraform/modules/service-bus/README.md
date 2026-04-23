# Service Bus Module

Creates a private Service Bus namespace and the required 18 queues.

Security defaults:
- local auth disabled
- public network access disabled
- TLS 1.2 minimum

Operational defaults:
- dead-letter on expiration
- duplicate detection enabled
- max delivery count and lock settings for poison message handling baseline
