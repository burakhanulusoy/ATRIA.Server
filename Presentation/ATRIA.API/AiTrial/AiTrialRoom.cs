namespace ATRIA.API.AiTrial;

// Denemeye katılan kişi. Atria hesabı YOK: kişiyi bağlantısındaki gizli anahtar tanıtır.
public class AiTrialGuest(string name, bool isHost, string key)
{
    public Guid Id { get; } = Guid.NewGuid();   // LiveKit'teki kimliği
    public string Name { get; } = name;
    public bool IsHost { get; } = isHost;
    public string Key { get; } = key;

    public bool? Accepted { get; set; }         // null: henüz cevaplamadı
    public DateTime? LastSeenAt { get; set; }
}

// Bir deneme toplantısı. SADECE BELLEKTE durur: veritabanına ve diske hiçbir şey yazılmaz, uygulama kapanınca kaybolur.
// Birkaç kişi aynı anda ses gönderdiği için listelere her erişim kilit altındadır.
public class AiTrialRoom(string title, IReadOnlyList<AiTrialGuest> guests)
{
    private const double MaxTranscribedSeconds = 2 * 60 * 60;   // Bütün konuşmaların toplamı: açık unutulursa para harcamasın
    private static readonly TimeSpan OnlineWindow = TimeSpan.FromSeconds(12);

    private readonly object gate = new();
    private readonly List<AiTrialLine> lines = [];
    private double transcribedSeconds;
    private decimal costUsd;
    private int pendingAudioCount;
    private bool acceptsAudio = true;
    private AiTrialStatus status = AiTrialStatus.Collecting;
    private AiTrialSummary? summary;
    private string? failureMessage;

    public string Title { get; } = title;
    public IReadOnlyList<AiTrialGuest> Guests { get; } = guests;
    public DateTime CreatedAt { get; } = DateTime.UtcNow;

    // "meeting-" ya da "call-" ile başlamaz: LiveKit webhook'u bu odayı tanımaz ve yok sayar
    public string RoomName { get; } = $"ai-trial-{Guid.NewGuid():N}";

    public int PendingAudioCount
    {
        get
        {
            lock (gate)
            {
                return pendingAudioCount;
            }
        }
    }

    // Ses parçası OpenAI'a gitmeden önce yer ayırır. Toplantı bittiyse ya da toplam süre dolduysa false.
    public bool TryBeginAudio(double seconds)
    {
        lock (gate)
        {
            if (!acceptsAudio || transcribedSeconds + seconds > MaxTranscribedSeconds)
            {
                return false;
            }

            pendingAudioCount++;
            transcribedSeconds += seconds;
            return true;
        }
    }

    // Yazıya çevrilen parçayı ekler. Boş metin (öksürük, gürültü) satır olmaz ama masrafı sayılır.
    public void CompleteAudio(AiTrialGuest guest, DateTime startedAt, double seconds, string text, decimal cost)
    {
        lock (gate)
        {
            pendingAudioCount--;
            costUsd += cost;

            if (text.Length > 0)
            {
                lines.Add(new AiTrialLine(lines.Count + 1, guest.Name, startedAt, seconds, text));
            }
        }
    }

    public void FailAudio(double seconds)
    {
        lock (gate)
        {
            pendingAudioCount--;
            transcribedSeconds -= seconds;
        }
    }

    // "Bitir ve özetle". Özet hazırlanırken ya da hazırken false; başarısız olduysa yeniden denenebilir.
    public bool TryStartSummary()
    {
        lock (gate)
        {
            if (status == AiTrialStatus.Summarizing || status == AiTrialStatus.Ready)
            {
                return false;
            }

            status = AiTrialStatus.Summarizing;
            failureMessage = null;
            return true;
        }
    }

    public void StopAudio()
    {
        lock (gate)
        {
            acceptsAudio = false;
        }
    }

    public void AddCost(decimal cost)
    {
        lock (gate)
        {
            costUsd += cost;
        }
    }

    public void SetSummary(AiTrialSummary result)
    {
        lock (gate)
        {
            summary = result;
            status = AiTrialStatus.Ready;
        }
    }

    public void SetFailed(string message)
    {
        lock (gate)
        {
            failureMessage = message;
            status = AiTrialStatus.Failed;
        }
    }

    // Konuşma metni, söyleniş sırasıyla (parçalar OpenAI'dan karışık sırada dönebilir)
    public List<AiTrialLine> GetTranscript()
    {
        lock (gate)
        {
            return lines.OrderBy(l => l.StartedAt).ToList();
        }
    }

    public AiTrialState GetState(int afterSequence)
    {
        DateTime onlineSince = DateTime.UtcNow - OnlineWindow;

        lock (gate)
        {
            List<AiTrialGuestState> guestStates = Guests
                .Select(g => new AiTrialGuestState(g.Name, g.IsHost, g.Accepted, g.LastSeenAt >= onlineSince))
                .ToList();

            return new AiTrialState(
                status,
                guestStates,
                lines.Where(l => l.Sequence > afterSequence).ToList(),
                Math.Round(transcribedSeconds / 60, 1),
                Math.Round(costUsd, 3),
                summary,
                failureMessage);
        }
    }
}