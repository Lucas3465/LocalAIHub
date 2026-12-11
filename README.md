# LocalAIHub

**A local AI desktop application powered by Ollama.**

LocalAIHub is a Windows desktop application built with WPF and .NET 10, designed to provide a centralized interface for managing local AI models and interacting with them through Ollama.

The project aims to offer a practical environment for working with local language models, managing conversations, monitoring hardware resources, and using additional tools such as web search.

## Features

- **Ollama integration:** Connect to a local Ollama instance and interact with locally hosted models.
- **Model management:** Browse, download, and manage available models.
- **AI conversations:** Create and manage conversations with local models.
- **Hardware monitoring:** Display hardware information and monitor GPU resources.
- **Model compatibility:** Provide hardware-based model recommendations.
- **Web search:** Extend AI interactions with web search providers, including SearXNG and Tavily.
- **File support:** Work with supported attachments and documents.
- **Document export:** Export content to PDF and Word documents.
- **Customization:** Configure application preferences and appearance.

## Technologies

- C#
- .NET 10
- WPF
- Ollama
- LibreHardwareMonitor
- NuGet packages

## Requirements

- Windows 10 or Windows 11.
- .NET 10 SDK.
- Ollama installed and running locally.
- At least one Ollama model downloaded to use for conversations.

Additional configuration may be required to enable web search providers.

## Getting Started

### 1. Install Ollama

Download and install Ollama:

https://ollama.com/

Make sure the Ollama service is running.

### 2. Clone the repository

```bash
git clone https://github.com/Lucas3465/LocalAIHub.git
cd LocalAIHub
```

### 3. Restore dependencies

```bash
dotnet restore
```

### 4. Build the project

```bash
dotnet build
```

### 5. Run the application

```bash
dotnet run
```

## Web Search Providers

LocalAIHub supports configurable web search providers.

- **SearXNG:** Can be configured using an available SearXNG instance.
- **Tavily:** Requires an API key supplied by the user.

Web search is an optional feature and does not replace the local Ollama functionality.

## Configuration and Privacy

Application settings are stored locally on the user's Windows profile.

Tavily API credentials are protected using Windows Data Protection API (DPAPI), scoped to the current Windows user.

LocalAIHub is designed to work with locally hosted Ollama models. External services are only used when the corresponding optional features are configured.

## License

The original LocalAIHub code is licensed under the MIT License.

Third-party libraries and components remain subject to their respective licenses and terms. See `THIRD-PARTY-NOTICES.md` for additional information.

## Contributions

Contributions, suggestions, and bug reports are welcome.

