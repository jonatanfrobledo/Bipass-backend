using Application.Interfaces;
using Application.Models.Requests;
using Domain.Entities;
using Domain.Interfaces;
using Microsoft.Extensions.Configuration;

namespace Application.Services
{
    public class OrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly ITicketTypeRepository _ticketTypeRepository;
        private readonly IConfiguration _configuration;
        private readonly IEmailNotificationService _emailNotificationService;

        public OrderService(
            IOrderRepository orderRepository,
            ITicketTypeRepository ticketTypeRepository,
            IConfiguration configuration,
            IEmailNotificationService emailNotificationService)
        {
            _orderRepository = orderRepository;
            _ticketTypeRepository = ticketTypeRepository;
            _configuration = configuration;
            _emailNotificationService = emailNotificationService;
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int id)
        {
            var order = await _orderRepository.GetOrderById(id);
            if (order == null) return null;

            return new OrderDto
            {
                Id = order.Id,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                OrderDate = order.OrderDate,
                OrderItems = order.OrderItems.Select(oi => new OrderItemDto
                {
                    Id = oi.Id,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    TicketTypeName = oi.TicketType?.Name ?? "Entrada",
                    EventTitle = oi.TicketType?.Event?.Name ?? "Evento BIPASS",
                    EventLocation = oi.TicketType?.Event?.Venue?.Name ?? "Centro de Eventos Rosario",
                    EventDate = oi.TicketType?.Event?.Date != default
                        ? oi.TicketType.Event.Date.ToString("yyyy-MM-dd")
                        : DateTime.Now.ToString("yyyy-MM-dd")
                }).ToList()
            };
        }

        public async Task<List<OrderDto>> GetOrdersByUserIdAsync(int userId)
        {
            var orders = await _orderRepository.GetOrdersByUser(userId);
            return orders.Select(o => new OrderDto
            {
                Id = o.Id,
                Status = o.Status,
                TotalAmount = o.TotalAmount,
                OrderDate = o.OrderDate,
                OrderItems = o.OrderItems.Select(oi => new OrderItemDto
                {
                    Id = oi.Id,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    TicketTypeName = oi.TicketType?.Name ?? "Entrada",
                    EventTitle = oi.TicketType?.Event?.Name ?? "Evento BIPASS",
                    EventLocation = oi.TicketType?.Event?.Venue?.Name ?? "Centro de Eventos Rosario",
                    EventDate = oi.TicketType?.Event?.Date != default
                        ? oi.TicketType.Event.Date.ToString("yyyy-MM-dd")
                        : DateTime.Now.ToString("yyyy-MM-dd")
                }).ToList()
            }).ToList();
        }
        public async Task<int> AddOrderAsync(CreateOrderDto newOrderDto)
        {
            decimal totalAmount = 0;
            var order = new Order
            {
                UserId = newOrderDto.UserId,
                OrderDate = DateTime.Now,
                Status = "Pending",
                OrderItems = new List<OrderItem>()
            };

            foreach (var itemDto in newOrderDto.Items)
            {
                var ticketType = await _ticketTypeRepository.GetTicketTypeById(itemDto.TicketTypeId);
                if (ticketType == null || ticketType.QuantityAvailable < itemDto.Quantity)
                {
                    throw new Exception("Stock insuficiente para el tipo de entrada.");
                }

                ticketType.QuantityAvailable -= itemDto.Quantity;
                totalAmount += ticketType.Price * itemDto.Quantity;

                order.OrderItems.Add(new OrderItem
                {
                    TicketTypeId = itemDto.TicketTypeId,
                    Quantity = itemDto.Quantity,
                    UnitPrice = ticketType.Price
                });
            }

            order.TotalAmount = totalAmount;
            order.Status = "Completed";
            await _orderRepository.AddOrder(order);

            var fullOrder = await _orderRepository.GetOrderById(order.Id) ?? order;
            await _emailNotificationService.SendOrderConfirmationAsync(fullOrder);

            return order.Id;
        }
    }
}