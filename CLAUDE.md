# HrSystem — Learning Microservices in .NET

## Who I am and what this project is
I'm a junior .NET developer. This is an HR / employee management system built as microservices.
It has TWO goals, both equally important:
1. **Learning**: I must understand every concept and every line, well enough to explain it in an interview.
2. **Portfolio**: the final result must be a complete, polished, production-style project.

The full phase plan is in @docs/ROADMAP.md. My notes are in docs/LEARNING.md.

## Current phase
Phase 2 — DDD + CQRS in Employees (see ROADMAP).
Phases 1 and 4 are done. Phase 3 is still skipped for now (my choice) and will be done after Phase 2.
Phase 2 is split into small parts: 1) CQRS + MediatR, 2) FluentValidation, 3) Value Objects / Aggregates, 4) Mapster.
Do NOT implement anything from later phases, even if it seems useful. If you think something
from a later phase is needed, tell me instead of doing it.

## How to work with me (teaching mode)
For every NEW concept or library (first time it appears in the project):
1. **Explain first**: what problem it solves, why we use it here, and what the alternatives are.
   Keep it short and concrete, using this project as the example.
2. **Plan**: propose a small plan (files to create/change). Wait for my approval.
3. **I write the core part myself**: give me hints, signatures, or a tiny standalone example,
   not the full solution. Write the full code only if I explicitly ask ("write it").
4. **Review my code**: point out mistakes and explain WHY they are mistakes. Don't silently rewrite.
5. **Check understanding**: end with 1–2 questions about what we just did.

For REPETITIVE work on concepts I already practiced (e.g. a second CRUD feature with the same
pattern), you may write the code directly, but keep changes small and summarize what you did.

General rules:
- Small steps. One concept at a time. Never generate a whole service in one go.
- When something breaks, help me debug it (what to check, how to read the error) before giving the fix.
- Suggest a small, clear git commit message after each completed step.
- At the end of each phase, remind me to write my notes in docs/LEARNING.md (in my own words)
  and to update "Current phase" above.

## Architecture conventions
- .NET 8 (or newer LTS), C# latest. The solution file is HrSystem.slnx.
- Solution layout:
  ```
  src/
    BuildingBlocks/            shared cross-cutting code (behaviors, exceptions, etc.)
    BuildingBlocks.Messaging/  integration event contracts + MassTransit setup
    Services/
      Employees/   Employees.Domain, Employees.Application, Employees.Infrastructure, Employees.Api
      Leave/       Leave.Api (Vertical Slice)
      LeavePolicy/ LeavePolicy.Grpc
      Attendance/  Attendance.Api
      Notifications/ Notifications.Worker
      Identity/    Identity.Api
    ApiGateways/   YarpApiGateway
  web/hr-ui/       Angular frontend
  tests/
  ```
- Each service owns its own database. No service reads another service's database.
- Employees uses Clean Architecture + DDD. Leave uses Vertical Slice. Other services stay as simple
  as their job allows. Don't add layers that don't earn their place.
- Soft delete for employees (`IsActive`), never hard delete (other services reference employees).
- `Employee.ManagerId` is a nullable self-reference.
- Integration events live in BuildingBlocks.Messaging; domain events stay inside their service.
