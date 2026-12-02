namespace Kursach.Models
{
    public sealed class DemoMember
    {
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = "Пользователь";
        public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => part[0]));
    }
}
