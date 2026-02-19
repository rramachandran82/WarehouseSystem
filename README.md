src/InventoryService/  =>  Clean Architecture style
InventoryService.Api (Minimal API endpoints)
InventoryService.Application (CQRS handlers + validation)
InventoryService.Domain (entities + business rules)
InventoryService.Infrastructure (EF Core InMemory, repositories)
src/OrderService/ => Clean Architecture style
OrderService.Api (JWT auth + orders endpoints)
OrderService.Application (CQRS handlers + validation)
OrderService.Domain (entities + rules)
OrderService.Infrastructure (EF Core InMemory, Http client to Inventory, async worker)
tests/
InventoryService.Tests
OrderService.Tests
src/ApiGateway 

1) API Layer (InventoryService.Api / OrderService.Api)

Defines HTTP endpoints (GET/POST/PUT/PATCH)

Reads request data 

Performs authentication/authorization checks

Calls business logic via MediatR

Converts domain, app exceptions to HTTP results (400/401/403/409)

sample flow - 

POST /orders

Extract token claims, Parses request body, Creates a command object: CreateOrderCommand, Sends to MediatR [await mediator.Send(command)] Returns 201 or error response

2) MediatR 

API does not call services directly. So, mediator.Send(CreateOrderCommand) finds the correct handler: CreateOrderHandler 

3) Application Layer (Handlers + DTOs + Validation)

Handlers does Validation of  business workflow steps, Calls required dependencies (repositories), applies domain rules through domain entities, saves changes through repository

CreateOrderHandler, 
SearchOrdersHandler
AdjustQuantityHandler
GetLowStockProductsHandler

sample - Create Order flow :  CreateOrderHandler -> It validates input (must have at least 1 item, quantities > 0) For each product, it calls InventoryService and checks existence of 
product id, whether quantity <= available , persists order (in memory context) via repository - stock deduction and returns order dto 

4) Repository Layer (Infrastructure)

EF Core InMemory is used.

Example:- 
AddAsync(order)
GetByIdAsync(id)
SearchAsync(... )
SaveChangesAsync()

if some change with respect to persistence, then only infrastructure changes but Application & Domain remain the same

5) EF Core InMemory - supports / achieves  Entity mapping, Querying/paging, repository pattern, async calls 

6) Domain Rules : Domain Layer 
example :- 
Product cannot go below 0 stock, Order must have at least 1 item
OrderItem quantity must be > 0

User calls:
POST /products/{id}/adjust-quantity { quantity: -5 }

Flow:

API reads id + qty, creates AdjustQuantityCommand
MediatR routes it to AdjustQuantityHandler
Handler loads Product via repository
Domain method AdjustQuantity(-5) enforces - no less than zero rule 
Repository/EF persists new quantity
API returns 200 or 409 (if domain rejected)

Order create example 
User calls:
POST /orders with items
Flow:
API validates JWT + claims + role
MediatR dispatches CreateOrderCommand Handler - calls InventoryService to validate stock
creates Order saves to EF InMemory - enqueues async worker request - Worker later calls Inventory adjust quantity. 

