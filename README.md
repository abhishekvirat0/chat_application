# SecureChat

An End-to-End Encrypted Real-Time Chat Application built with ASP.NET Core, SignalR, Vue 3, and the Web Cryptography API.

## How to run the backend
1. Open a terminal to the `Backend` directory: `cd Backend`
2. Run `dotnet run`
3. The server will start natively on `http://localhost:5000`

## How to run the frontend
1. Open a terminal to the `Frontend` directory: `cd Frontend`
2. Ensure you have installed packages: `npm install`
3. Start the Vite dev server: `npm run dev`
4. Visit `http://localhost:5173` in your browser.

## Architecture

* **Backend**: Follows the MVC pattern with `ChatHub` for WebSocket communication, `ChatService` for managing user state, and `MessageValidator` utility to reject poorly formatted requests.
* **Frontend**: Vue 3 application built cleanly without complex state managers. Features a beautifully crafted, dark-mode CSS UI mimicking responsive chat layouts.

## Message Format

Data takes the following structure over WebSocket:
```json
{
  "type": "connect|presence|typing|chat|error",
  "senderId": "[string]",
  "receiverId": "[string]",
  "data": "[encrypted b64 string | plaintext public key]",
  "signature": "[IV for decryption]"
}
```

## How Encryption is Handled

This application relies exclusively on the **Web Cryptography API**.

1. **Key Generation (ECDH)**: As soon as the user confirms their username, a fresh ECDH Public-Private Key Pair is generated securely inside the browser.
2. **Key Exchange**: The Public Key is serialized and sent to the server in the `connect` packet. When other users are notified of your presence via a `presence` datagram, your public key is attached.
3. **Key Derivation (AES-GCM)**: Upon receiving another user's public key, the client independently combines it with its own private key using ECDH to create a unique **Shared Secret**. This Secret is imported as a permanent 256-bit AES-GCM Key.
4. **Encryption (Confidentiality & Authenticity)**: Before text strings are sent over standard WebSocket channels, they are symmetrically encrypted into base64 utilizing AES-GCM with a randomized `IV` (Initialization Vector - sent cleanly in the `signature` field).
5. **Decryption and Verification**: The receiver pulls the payload and `IV`, feeding it securely into AES-GCM. Because AES-GCM implicitly provides authenticity validation (using an authentication tag embedded in the ciphertext stream), **tampered messages inherently fail to decrypt**, correctly meeting the constraints.

*Important Note: Since the AES derivations take place purely in the client's Web Crypto module, the server never decrypts or accesses the `AES Key`. It acts purely as a message router.*

## Testing Limits and Future Improvements

* **Identity Verification (Man In The Middle Attack)**: The current implementation sends the Public Key plainly through the server WebSocket proxy. A malicious server mapping could substitute its own public key to impersonate end points. Adding out-of-band fingerprint validations or a public key hashing exchange could limit server overreach.
* **Forward Secrecy**: We currently generate the ECDH keys per app start up. Utilizing the Double Ratchet Algorithm with rotating message keys could provide Forward Secrecy, eliminating retroactive decryption if keys leak.
* **Groups**: One-on-one encryption scales fine through simple key generation. Implementing room-based secure routing limits the AES-GCM methodology without implementing more complex Multi-Cast Key Generation scenarios or Pairwise exchanges.
