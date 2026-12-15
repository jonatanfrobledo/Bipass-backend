using Application.Models;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services
{
    public record DeleteUserResult(bool Success, string Message);

    public class UserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IOrderRepository _orderRepository;
        private readonly IEventRepository _eventRepository;

        public UserService(
            IUserRepository userRepository,
            IOrderRepository orderRepository,
            IEventRepository eventRepository)
        {
            _userRepository = userRepository;
            _orderRepository = orderRepository;
            _eventRepository = eventRepository;
        }

        public async Task AddUserAsync(User newUser)
        {
            newUser.IsActive = true;
            await _userRepository.AddUser(newUser);
        }

        public async Task<UserDto?> GetUserByIdAsync(int id)
        {
            var user = await _userRepository.GetUserById(id);
            if (user == null) return null;

            return await MapToDtoAsync(user);
        }

        public async Task<List<UserDto>> GetAllUsersAsync()
        {
            var users = await _userRepository.GetAllUsers();
            var dtos = new List<UserDto>();

            foreach (var user in users)
            {
                dtos.Add(await MapToDtoAsync(user));
            }

            return dtos;
        }

        public async Task UpdateUserAsync(User updatedUser)
        {
            var userToUpdate = await _userRepository.GetUserById(updatedUser.Id);

            if (userToUpdate != null)
            {
                userToUpdate.FirstName = updatedUser.FirstName;
                userToUpdate.LastName = updatedUser.LastName;
                userToUpdate.PhoneNumber = updatedUser.PhoneNumber;
                userToUpdate.Role = updatedUser.Role;
                userToUpdate.IsActive = updatedUser.IsActive;

                await _userRepository.UpdateUserAsync(userToUpdate);
            }
        }

        public async Task<DeleteUserResult> DeleteUserAsync(int id)
        {
            var user = await _userRepository.GetUserById(id);
            if (user == null)
            {
                return new DeleteUserResult(false, "Usuario no encontrado.");
            }

            // Regla de negocio: no dar de baja lógica si tiene compras/entradas o si es organizador con eventos.
            var orders = await _orderRepository.GetOrdersByUser(id);
            int ordersCount = orders.Count;
            int ticketsCount = orders
                .Where(o => o.OrderItems != null)
                .Sum(o => o.OrderItems.Sum(oi => oi.Quantity));

            if (ordersCount > 0 || ticketsCount > 0)
            {
                return new DeleteUserResult(
                    false,
                    $"No se puede eliminar al usuario porque tiene {ticketsCount} entrada(s) en {ordersCount} compra(s) realizada(s)."
                );
            }

            var events = await _eventRepository.GetEventsByOrganizerId(id);
            if (events.Count > 0)
            {
                return new DeleteUserResult(
                    false,
                    $"No se puede eliminar al organizador porque tiene {events.Count} evento(s) publicado(s)."
                );
            }

            await _userRepository.DeleteUser(id);
            return new DeleteUserResult(true, "Usuario desactivado correctamente.");
        }

        private async Task<UserDto> MapToDtoAsync(User user)
        {
            var orders = await _orderRepository.GetOrdersByUser(user.Id);
            int ticketsCount = orders
                .Where(o => o.OrderItems != null)
                .Sum(o => o.OrderItems.Sum(oi => oi.Quantity));

            int publishedEventsCount = 0;
            if (user.Role == Domain.Enums.UserRole.Organizer)
            {
                var events = await _eventRepository.GetEventsByOrganizerId(user.Id);
                publishedEventsCount = events.Count;
            }

            return new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber,
                Role = user.Role,
                IsActive = user.IsActive,
                TicketsCount = ticketsCount,
                PublishedEventsCount = publishedEventsCount
            };
        }
    }
}