using System;
using System.Collections.Generic;
using System.Text;

namespace Viatix.Core.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }

        // Almacenar contraseña hasheada
        public string PasswordHash { get; set; } = string.Empty;

        // Definir el tipo de usuario
        public string Role { get; set; } = "Traveler";
    }
}
