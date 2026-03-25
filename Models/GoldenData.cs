using System.Text.Json;
using System.Text.Json.Serialization;

namespace GraphConnectorFunctions.Models
{
    // Root myDeserializedClass = JsonConvert.DeserializeObject<List<Root>>(myJsonResponse);
    public class Answer
    {
        public string type { get; set; }
        public string question { get; set; }
        public string locale { get; set; }
        public JsonElement answer { get; set; }
        [JsonIgnore]
        public string? AnswerAsString =>
            answer.ValueKind == JsonValueKind.String ? answer.GetString() :
            answer.ValueKind == JsonValueKind.Object ? answer.GetRawText() :
            null;
        public string slug { get; set; }
        public bool? required { get; set; }
        public List<string> options { get; set; }
        public string opportunityId { get; set; }
        public string opportunityOrganizationId { get; set; }
        public string storageLocation { get; set; }
        public string storedAs { get; set; }
        public string suggestedQuestionId { get; set; }
        public string suggestedOrganizationId { get; set; }
        public string registrationId { get; set; }
        public string opportunityOrganizationName { get; set; }
        public string suggestedOrganizationName { get; set; }
        public string placeholder { get; set; }
        public int? price { get; set; }
        public string help { get; set; }
        public Conditionals conditionals { get; set; }
        public double? fee { get; set; }
    }

    public class Condition
    {
        public string question { get; set; }
        public string answer { get; set; }
    }

    public class Conditionals
    {
        public bool enabled { get; set; }
        public List<Condition> conditions { get; set; }
    }

    public class Contact
    {
        public string type { get; set; }
        public string value { get; set; }
    }

    public class Footprint
    {
        public string id { get; set; }
        public string type { get; set; }
        public string name { get; set; }
        public string slug { get; set; }
    }

    public class GuestAccess
    {
        public string allowed { get; set; }
        public int? limit { get; set; }
    }

    public class Location
    {
        public string id { get; set; }
        public string address { get; set; }
        public string city { get; set; }
        public string state { get; set; }
        public string zip { get; set; }
        public string county { get; set; }
        public string country { get; set; }
        public double? latitude { get; set; }
        public double? longitude { get; set; }
        public string details { get; set; }
    }

    public class MailingAddress
    {
    }

    public class Opportunity
    {
        public string id { get; set; }
        public string type { get; set; }
        public string name { get; set; }
        public string status { get; set; }
        public string description { get; set; }
        public Location location { get; set; }
        public double rating { get; set; }
        public string contactName { get; set; }
        public string contactNumber { get; set; }
        public List<string> tags { get; set; }
        public GuestAccess guestAccess { get; set; }
        public bool requireGuestInfo { get; set; }
        public int? minAge { get; set; }
        public object maxAge { get; set; }
        public List<Footprint> footprints { get; set; }
        public string footprintCollection { get; set; }
        public string allNothingCancelMethod { get; set; }
    }

    public class Organization
    {
        public string name { get; set; }
        public string id { get; set; }
    }

    public class Registration
    {
        public string id { get; set; }
        public string status { get; set; }
        public double hours { get; set; }
        public double value { get; set; }
        public DateTime createdAt { get; set; }
        public DateTime updatedAt { get; set; }
        public List<Answer> answers { get; set; }
    }

    public class GoldenEntry
    {
        public Organization organization { get; set; }
        public Opportunity opportunity { get; set; }
        public Timeslot timeslot { get; set; }
        public Volunteer volunteer { get; set; }
        public Registration registration { get; set; }
    }

    public class Timeslot
    {
        public string id { get; set; }
        public DateTime start { get; set; }
        public DateTime end { get; set; }
        public int current { get; set; }
        public object max { get; set; }
        public string timeType { get; set; }
        public bool isCancelled { get; set; }
        public bool available { get; set; }
        public double? defaultHours { get; set; }
        public int? goal { get; set; }
    }

    public class Volunteer
    {
        public string id { get; set; }
        public string name { get; set; }
        public string firstName { get; set; }
        public string lastName { get; set; }
        public string email { get; set; }
        public string phone { get; set; }
        public string avatar { get; set; }
        public bool is18Plus { get; set; }
        public List<Contact> contacts { get; set; }
        public string locale { get; set; }
        public string language { get; set; }
        public string zip { get; set; }
        public string zipCountry { get; set; }
        public string pronouns { get; set; }
        public string emergencyContactName { get; set; }
        public string emergencyContactNumber { get; set; }
        public string profileGender { get; set; }
        public string shirtSize { get; set; }
        public string unisexShirtSize { get; set; }
        public DateTime? dateOfBirth { get; set; }
        public MailingAddress mailingAddress { get; set; }
        public string dietaryRestrictions { get; set; }
        public string whitelabel { get; set; }
        public List<VolunteerQuestionAnswer> volunteerQuestionAnswers { get; set; }
        public string phoneCountry { get; set; }
        public string middleName { get; set; }
    }

    public class VolunteerQuestionAnswer
    {
        public string opportunityId { get; set; }
        public string opportunityOrganizationId { get; set; }
        public string type { get; set; }
        public string locale { get; set; }
        public List<string> options { get; set; }
        public bool required { get; set; }
        public string storageLocation { get; set; }
        public string storedAs { get; set; }
        public string suggestedQuestionId { get; set; }
        public string suggestedOrganizationId { get; set; }
        public string question { get; set; }
        public JsonElement answer { get; set; }
        [JsonIgnore]
        public string? AnswerAsString =>
            answer.ValueKind == JsonValueKind.String ? answer.GetString() :
            answer.ValueKind == JsonValueKind.Object ? answer.GetRawText() :
            null;
        public string registrationId { get; set; }
        public string opportunityOrganizationName { get; set; }
        public string suggestedOrganizationName { get; set; }
        public string slug { get; set; }
        public int? price { get; set; }
        public string help { get; set; }
        public Conditionals conditionals { get; set; }
        public double? fee { get; set; }
    }


    //    // Root myDeserializedClass = JsonConvert.DeserializeObject<List<Root>>(myJsonResponse);
    //    public class Answer
    //    {
    //        public string type { get; set; }
    //        public string locale { get; set; }
    //        public bool required { get; set; }
    //        public string question { get; set; }
    //        //public string answer { get; set; }
    //        public JsonElement answer { get; set; }

    //        [JsonIgnore]
    //        public string? AnswerAsString =>
    //            answer.ValueKind == JsonValueKind.String ? answer.GetString() :
    //            answer.ValueKind == JsonValueKind.Object ? answer.GetRawText() :
    //            null;
    //        public string slug { get; set; }
    //        public List<string> options { get; set; }
    //        public string placeholder { get; set; }
    //        public string opportunityId { get; set; }
    //        public string opportunityOrganizationId { get; set; }
    //        public string storageLocation { get; set; }
    //        public string registrationId { get; set; }
    //        public string opportunityOrganizationName { get; set; }
    //    }

    //    public class Contact
    //    {
    //        public string type { get; set; }
    //        public string value { get; set; }
    //    }

    //    public class Footprint
    //    {
    //        public string id { get; set; }
    //        public string type { get; set; }
    //        public string name { get; set; }
    //        public string slug { get; set; }
    //        public bool useDecimal { get; set; }
    //        public string helpText { get; set; }
    //    }

    //    public class GuestAccess
    //    {
    //        public string allowed { get; set; }
    //        public int limit { get; set; }
    //    }

    //    public class Location
    //    {
    //        public string id { get; set; }
    //        public string address { get; set; }
    //        public double? latitude { get; set; }
    //        public double? longitude { get; set; }
    //    }

    //    public class MailingAddress
    //    {
    //    }

    //    public class Opportunity
    //    {
    //        public string id { get; set; }
    //        public string type { get; set; }
    //        public string name { get; set; }
    //        public string status { get; set; }
    //        public string description { get; set; }
    //        public Location location { get; set; }
    //        public double rating { get; set; }
    //        public string contactName { get; set; }
    //        public string contactNumber { get; set; }
    //        public List<string> tags { get; set; }
    //        public GuestAccess guestAccess { get; set; }
    //        public bool requireGuestInfo { get; set; }
    //        public int? minAge { get; set; }
    //        public int? maxAge { get; set; }
    //        public List<Footprint> footprints { get; set; }
    //        public string footprintCollection { get; set; }
    //    }

    //    public class Organization
    //    {
    //        public string name { get; set; }
    //        public string id { get; set; }
    //    }

    //    public class Registration
    //    {
    //        public string id { get; set; }
    //        public string status { get; set; }
    //        public DateTime createdAt { get; set; }
    //        public DateTime updatedAt { get; set; }
    //        public double? hours { get; set; }
    //        public double? value { get; set; }
    //        public List<Answer> answers { get; set; }
    //    }

    //    public class GoldenEntry
    //    {
    //        public Organization organization { get; set; }
    //        public Opportunity opportunity { get; set; }
    //        public Timeslot timeslot { get; set; }
    //        public Volunteer volunteer { get; set; }
    //        public Registration registration { get; set; }
    //    }

    //    public class Timeslot
    //    {
    //        public string id { get; set; }
    //        public DateTime start { get; set; }
    //        public DateTime end { get; set; }
    //        public int current { get; set; }
    //        [JsonPropertyName("max")]
    //        public JsonElement Max { get; set; }

    //        [JsonIgnore]
    //        public int? MaxAsInt =>
    //            Max.ValueKind == JsonValueKind.Number ? Max.GetInt32() :
    //            Max.ValueKind == JsonValueKind.String && int.TryParse(Max.GetString(), out var i) ? i :
    //            null;

    //        [JsonIgnore]
    //        public bool MaxIsUnlimited =>
    //            Max.ValueKind == JsonValueKind.String &&
    //            string.Equals(Max.GetString(), "unlimited", StringComparison.OrdinalIgnoreCase);

    //        public string timeType { get; set; }
    //        public bool isCancelled { get; set; }
    //        public bool available { get; set; }
    //    }

    //    public class Volunteer
    //    {
    //        public string id { get; set; }
    //        public string name { get; set; }
    //        public string firstName { get; set; }
    //        public string middleName { get; set; }
    //        public string lastName { get; set; }
    //        public string email { get; set; }
    //        public string phone { get; set; }
    //        public string phoneCountry { get; set; }
    //        public string avatar { get; set; }
    //        public bool is18Plus { get; set; }
    //        public string locale { get; set; }
    //        public string language { get; set; }
    //        public string zip { get; set; }
    //        public string zipCountry { get; set; }
    //        public string pronouns { get; set; }
    //        public string emergencyContactName { get; set; }
    //        public string emergencyContactNumber { get; set; }
    //        public string profileGender { get; set; }
    //        public string unisexShirtSize { get; set; }
    //        public DateTime dateOfBirth { get; set; }
    //        public MailingAddress mailingAddress { get; set; }
    //        public List<VolunteerQuestionAnswer> volunteerQuestionAnswers { get; set; }
    //        public string dietaryRestrictions { get; set; }
    //        public string shirtSize { get; set; }
    //        public List<Contact> contacts { get; set; }
    //    }

    //    public class VolunteerQuestionAnswer
    //    {
    //        public string opportunityId { get; set; }
    //        public string opportunityOrganizationId { get; set; }
    //        public string type { get; set; }
    //        public string locale { get; set; }
    //        public bool required { get; set; }
    //        public string storageLocation { get; set; }
    //        public string question { get; set; }

    //        [JsonPropertyName("answer")]
    //        public JsonElement answer { get; set; }

    //        [JsonIgnore]
    //        public string? AnswerAsString =>
    //            answer.ValueKind == JsonValueKind.String ? answer.GetString() :
    //            answer.ValueKind == JsonValueKind.Object ? answer.GetRawText() :
    //            null;

    //        public string slug { get; set; }
    //        public string opportunityOrganizationName { get; set; }
    //        public string registrationId { get; set; }
    //    }


}
