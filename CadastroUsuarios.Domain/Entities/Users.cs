using System.ComponentModel.DataAnnotations;

namespace CadastroUsuarios.Domain.Entities
{
    public class Users
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required")]
        [MinLength(3)]
        public string Name { get; set; }

        [Range(18, 120)]
        public int Age { get; set; }

        [Required]
        public string Country { get; set; }

        [Required]
        [StringLength(11, MinimumLength = 11)]
        public string Cpf { get; set; }

        [Required]
        public string Email { get; set; }
    }
}
