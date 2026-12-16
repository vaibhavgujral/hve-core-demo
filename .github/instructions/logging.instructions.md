---
applyTo: '**/*.cs'
description: 'Team logging rules'
---
- Use ILogger with structured message templates, never string interpolation.
- Every public endpoint logs one Information entry with the route name.