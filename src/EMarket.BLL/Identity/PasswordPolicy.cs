namespace EMarket.BLL.Identity
{
    public static class PasswordPolicy
    {
        // Very common passwords (case does not matter)
        private static readonly HashSet<string> Common = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "password", "password1", "password12", "password123", "password1234", "password12345",
            "passw0rd", "p@ssw0rd", "p@ssword", "p@ssword1",
            "qwerty123", "qwerty1234", "qwerty12345", "qwertyuiop", "qwerty12", "qwertyui",
            "12345678", "123456789", "1234567890", "12345678910", "11111111", "00000000",
            "87654321", "987654321", "1q2w3e4r", "1q2w3e4r5t", "1qaz2wsx", "zaq12wsx", "qazwsx123",
            "abc12345", "abcd1234", "abc123456", "abcd12345",
            "welcome1", "welcome12", "welcome123", "letmein123",
            "iloveyou1", "iloveyou12", "iloveyou123",
            "admin123", "admin1234", "admin12345", "administrator", "adminadmin",
            "changeme", "changeme123", "football1", "football123", "baseball1",
            "dragon123", "monkey123", "sunshine1", "sunshine123", "princess1", "princess123",
            "superman1", "master123", "shadow123", "trustno1", "charlie1", "michael1",
            "jennifer1", "jessica1", "ashley123", "daniel123", "hunter123", "freedom1",
            "whatever1", "starwars1", "computer1", "internet1", "flower123",
            "hello123", "hello1234", "hello12345", "test1234", "test12345", "testing123",
            "user1234", "login123", "default1", "secret123", "mustang1", "access123",
            "batman123", "pokemon1", "liverpool1", "arsenal1", "chelsea1", "lovely123",
            "bangladesh", "bangladesh1", "bangladesh123", "dhaka1234", "dhaka12345",
            "khulna123", "india123", "cricket123", "tigers123", "emarket123", "emarket1234"
        };

        // True if the password is in the list
        public static bool IsCommon(string password)
        {
            return Common.Contains(password);
        }
    }
}
