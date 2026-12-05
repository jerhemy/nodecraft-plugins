# LLM Chat

Calls any OpenAI-compatible chat endpoint (OpenAI, OpenRouter, Groq, Mistral, Ollama, LM Studio, vLLM, llama.cpp and others) and returns the reply as text or parsed JSON.

**Node:** LLM Chat (`llm.chat`, under *AI → LLM*). **Needs:** nothing, so it loads without approval.

- **Endpoint:** an *OpenAI-compatible endpoint* credential holding the base URL, API key and default model. The *Base URL* parameter overrides it, or replaces it for local servers that need no key (Ollama is `http://localhost:11434/v1`).
- **Prompt, System prompt, Messages, Model** are inputs, so they take expressions such as `Summarize: {{ JSON.stringify($json) }}`. *Messages* takes earlier conversation as `[{ role, content }]`; connect a previous LLM Chat's `messages` to continue a conversation.
- **Response format:** *Text*, *JSON* (asks for a JSON object and parses it into `json`), or *JSON schema* (the reply must match your schema). Code fences around the JSON are removed.
- **Result:** `{ text, json, model, finishReason, usage, messages, durationMs }`. A reply cut off at *Max tokens* logs a warning. Rate limits (429) and server errors are retryable.
- Also has *Temperature*, *Max tokens*, *Extra request fields* (merged into the request, e.g. `{ "top_p": 0.9 }`), *Timeout* and *Ignore TLS errors*.
