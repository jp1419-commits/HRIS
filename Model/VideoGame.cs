namespace HRIS.Model
{
    public class VideoGame
    {
        public int Id { get; set; }
        public string? Title { get; set; }
        public string? Platform { get; set; }

        public int? DeveloperId { get; set; }
        public Developer? Developer { get; set; }

        public int? PublisherId { get; set; }
        public Publisher? Publisher { get; set; }

        //public int? VideoGameDetailsId { get; set; }
        public VideoGameDetails? VideoGameDetails { get; set; }

        public int? GenreID { get; set; }
        public Genre? Genres { get; set; }

    }
}
