namespace ApiWeb.Responses
{
    //Estandar de respuestas de la API   
    public class ApiResponse<T>
    {
        public bool IsSuccess { get; set; }
        public T? Data { get; set; }
        public string? Message { get; set; }
        public List<ApiError>? Errors { get; set; }
    }   
}
