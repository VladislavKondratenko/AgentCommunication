# Встановлює у Windows найновіший реліз утиліти, зокрема пробний (X31, X37). Запуск у PowerShell:
#   irm https://raw.githubusercontent.com/VladislavKondratenko/AgentCommunication/main/tools/install-release.ps1 | iex
# Інсталятор запускається, лише якщо його SHA-256 збігається із сумою, яку для файлу показує GitHub.
# Повідомлення англійською й без кирилиці: старі консолі Windows її псують.

# Окремий блок: через iex змінні й налаштування інакше лишилися б у сеансі людини.
& {
    $ErrorActionPreference = 'Stop'
    # Смуга поступу в Windows PowerShell 5.1 сповільнює скачування в рази.
    $ProgressPreference = 'SilentlyContinue'

    $repository = 'VladislavKondratenko/AgentCommunication'
    $assetName = 'AgentCommunication-win-Setup.exe'

    # Не /releases/latest: пробних релізів він не показує.
    $releases = Invoke-RestMethod "https://api.github.com/repos/$repository/releases?per_page=20"
    $release = $releases | Where-Object { $_.assets.name -contains $assetName } | Select-Object -First 1
    if (-not $release) {
        throw "No release with $assetName was found."
    }

    $asset = $release.assets | Where-Object name -eq $assetName
    if ($asset.digest -notmatch '^sha256:[0-9a-f]{64}$') {
        throw "GitHub shows no SHA-256 for $assetName. Nothing was installed."
    }

    $folder = Join-Path ([IO.Path]::GetTempPath()) "agentcomm-$([Guid]::NewGuid().ToString('N'))"
    $file = Join-Path $folder $assetName
    New-Item -ItemType Directory $folder | Out-Null
    try {
        Write-Host "Downloading AgentCommunication $($release.tag_name)..."
        Invoke-WebRequest $asset.browser_download_url -OutFile $file -UseBasicParsing

        $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant()
        if ("sha256:$hash" -ne $asset.digest) {
            throw 'The SHA-256 of the downloaded file does not match GitHub. Nothing was installed.'
        }

        Write-Host 'The checksum matches. Installing...'
        # Не -Wait: він чекає й програм, які запустив інсталятор, тобто вікна утиліти, доки людина його не закриє.
        $setup = Start-Process $file -PassThru
        # Без збереженого дескриптора Windows PowerShell 5.1 не знає коду виходу.
        $null = $setup.Handle
        $setup.WaitForExit()
        if ($setup.ExitCode -ne 0) {
            throw "The installer ended with code $($setup.ExitCode)."
        }

        Write-Host 'Done.'
    }
    finally {
        Remove-Item $folder -Recurse -Force -ErrorAction SilentlyContinue
    }
}
