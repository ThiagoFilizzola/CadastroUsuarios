namespace CadastroUsuarios.Events
{
    public class UserCreatedEvent
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
    }
}
