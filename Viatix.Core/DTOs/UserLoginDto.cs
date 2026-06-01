using System;
using System.Collections.Generic;
using System.Text;

namespace Viatix.Core.DTOs
{
    public class UserLoginDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
