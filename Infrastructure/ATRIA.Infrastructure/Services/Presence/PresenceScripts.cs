namespace ATRIA.Infrastructure.Services.Presence;

// Ortak defterin (Redis) işlemleri. Redis'in kendi küçük dili Lua ile yazılır, çünkü Redis bir betiği TEK PARÇA çalıştırır:
// iki API aynı anda aynı kişiyi değiştirse bile biri biter, sonra öbürü başlar. "Oku, C#'ta hesapla, geri yaz" yapsaydık
// arada diğer API'nin yazdığı kaybolurdu.
//
// Defterin düzeni (isim ya da mesaj yok, sadece Id ve saat):
//   KEYS[1]  atria:presence:{şirket}     hash, her kişi bir satır: { "s": { API: geçerlilik sonu }, "a": son hareket, "w": uzakta mı (0/1) }
//   KEYS[2]  atria:presence:companies    içinde bağlı kişi olan şirketler
// Saatler milisaniye. Geçerlilik süresi Redis'in saatiyle ölçülür (bütün API'ler için tek saat), son hareket API'nin saatiyle.
internal static class PresenceScripts
{
    private const string Common = """
        local time = redis.call('TIME')
        local clock = time[1] * 1000 + math.floor(time[2] / 1000)

        local function read(user)
            local json = redis.call('HGET', KEYS[1], user)
            return json and cjson.decode(json) or nil
        end

        local function save(user, entry)
            redis.call('HSET', KEYS[1], user, cjson.encode(entry))
        end

        local function countAlive(entry)
            local alive = 0
            for server, expires in pairs(entry.s) do
                if expires > clock then alive = alive + 1 end
            end
            return alive
        end

        local function touch(company, keyTtl)
            redis.call('SADD', KEYS[2], company)
            redis.call('PEXPIRE', KEYS[1], keyTtl)
            redis.call('PEXPIRE', KEYS[2], keyTtl)
        end

        """;

    // Kişi bu API'ye bağlandı. ARGV: kişi, API, şirket, şimdi, kayıt süresi, defter süresi. Cevap 1: hiçbir API'de değildi (çevrimiçi oldu).
    public const string Connect = Common + """

        local user, server, company, now = ARGV[1], ARGV[2], ARGV[3], tonumber(ARGV[4])
        local entry = read(user)
        local isFirst = entry == nil or countAlive(entry) == 0
        if isFirst then entry = { s = {} } end

        entry.s[server] = clock + ARGV[5]
        entry.a = now
        entry.w = 0
        save(user, entry)
        touch(company, ARGV[6])
        return isFirst and 1 or 0
        """;

    // Kişinin bu API'deki son bağlantısı kapandı. ARGV: kişi, API. Cevap 1: başka API'de de yok (çevrimdışı oldu).
    public const string Disconnect = Common + """

        local user, server = ARGV[1], ARGV[2]
        local entry = read(user)
        if entry == nil then return 1 end

        entry.s[server] = nil
        if countAlive(entry) == 0 then
            redis.call('HDEL', KEYS[1], user)
            return 1
        end

        save(user, entry)
        return 0
        """;

    // Kişi hareket etti. ARGV: kişi, şimdi. Cevap 1: uzaktaydı (geri döndü).
    public const string RecordActivity = Common + """

        local user, now = ARGV[1], tonumber(ARGV[2])
        local entry = read(user)
        if entry == nil then return 0 end

        local wasAway = entry.w
        entry.a = now
        entry.w = 0
        save(user, entry)
        return wasAway
        """;

    // "Bunlar hâlâ bende." ARGV: API, şirket, kayıt süresi, defter süresi, sonra üçer üçer: kişi, son hareket, uzakta mı.
    // Defterde olmayan kişi (Redis yeniden başlamış) bu bilgilerle yeniden yazılır.
    public const string Refresh = Common + """

        local server, company = ARGV[1], ARGV[2]
        for i = 5, #ARGV, 3 do
            local user = ARGV[i]
            local entry = read(user) or { s = {}, a = tonumber(ARGV[i + 1]), w = tonumber(ARGV[i + 2]) }
            entry.s[server] = clock + ARGV[3]
            save(user, entry)
        end
        touch(company, ARGV[4])
        return 1
        """;

    // Kontrol turu. ARGV: şirket, bu andan önce hareket eden uzakta sayılır, kayıt süresi. Cevap üçer üçer: kişi, ne oldu, ne zamandan beri.
    // Değişikliği yapan ilk API cevabı alır, ikincisi boş alır: aynı kişi iki kez duyurulmaz.
    public const string Sweep = Common + """

        local company, idleBefore, lifetime = ARGV[1], tonumber(ARGV[2]), tonumber(ARGV[3])
        local all = redis.call('HGETALL', KEYS[1])
        local changes = {}
        for i = 1, #all, 2 do
            local user, entry = all[i], cjson.decode(all[i + 1])
            if countAlive(entry) == 0 then
                local lastSeen = entry.a
                for server, expires in pairs(entry.s) do lastSeen = math.max(lastSeen, expires - lifetime) end
                redis.call('HDEL', KEYS[1], user)
                table.insert(changes, user)
                table.insert(changes, 'dropped')
                table.insert(changes, lastSeen + 1)
            elseif entry.w == 0 and entry.a < idleBefore then
                entry.w = 1
                save(user, entry)
                table.insert(changes, user)
                table.insert(changes, 'idle')
                table.insert(changes, entry.a)
            end
        end
        if redis.call('HLEN', KEYS[1]) == 0 then redis.call('SREM', KEYS[2], company) end
        return changes
        """;

    // Şirkette çevrimiçi olanlar. Cevap ikişer ikişer: kişi, uzakta mı.
    public const string GetOnline = Common + """

        local all = redis.call('HGETALL', KEYS[1])
        local online = {}
        for i = 1, #all, 2 do
            local entry = cjson.decode(all[i + 1])
            if countAlive(entry) > 0 then
                table.insert(online, all[i])
                table.insert(online, entry.w)
            end
        end
        return online
        """;
}