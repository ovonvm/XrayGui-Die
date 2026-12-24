namespace ServiceLib.Models.Dto;

public class DownloadResult(bool success, string msg)
{
    public bool Success { get; set; } = success;
    public string Msg { get; set; } = msg;
}