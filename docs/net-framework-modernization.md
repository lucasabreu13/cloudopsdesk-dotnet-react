# .NET Framework Modernization Angle

The target implementation uses ASP.NET Core/.NET 9, but many enterprise .NET roles require maintaining or integrating with .NET Framework systems.

## How this project maps to that scenario

- Keep new APIs in ASP.NET Core.
- Wrap legacy .NET Framework services behind REST or queue adapters.
- Move shared contracts to neutral DTO packages when possible.
- Use SQL Server as an integration boundary only for stable read models, not as the primary coupling mechanism.
- Replace synchronous legacy calls with outbox plus message consumers when the workflow can be eventually consistent.

## Example migration plan

1. Identify .NET Framework modules by business capability.
2. Add contract tests around current behavior.
3. Expose a thin adapter API or queue consumer around the legacy module.
4. Move new features to .NET Core services.
5. Strangle old endpoints gradually behind API routing.
6. Retire direct database coupling after consumers move to API/event contracts.

## Interview phrasing

"I prefer not to rewrite legacy .NET Framework systems blindly. I would first isolate the capability, add tests around the behavior, expose a stable contract, then move new development to .NET Core while reducing coupling step by step."
