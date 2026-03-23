export const generateKeyPair = async () => {
    return await crypto.subtle.generateKey(
        { name: "ECDH", namedCurve: "P-256" },
        true,
        ["deriveKey", "deriveBits"]
    );
};

export const exportPublicKey = async (publicKey) => {
    const exported = await crypto.subtle.exportKey("jwk", publicKey);
    return JSON.stringify(exported);
};

export const importPublicKey = async (jwkString) => {
    const jwk = JSON.parse(jwkString);
    return await crypto.subtle.importKey(
        "jwk",
        jwk,
        { name: "ECDH", namedCurve: "P-256" },
        true,
        []
    );
};

export const deriveAesKey = async (privateKey, publicKey) => {
    return await crypto.subtle.deriveKey(
        { name: "ECDH", public: publicKey },
        privateKey,
        { name: "AES-GCM", length: 256 },
        true,
        ["encrypt", "decrypt"]
    );
};

export const encryptMessage = async (text, aesKey) => {
    const iv = crypto.getRandomValues(new Uint8Array(12));
    const encodedText = new TextEncoder().encode(text);

    const ciphertextBuffer = await crypto.subtle.encrypt(
        { name: "AES-GCM", iv },
        aesKey,
        encodedText
    );

    const ciphertextBase64 = btoa(String.fromCharCode(...new Uint8Array(ciphertextBuffer)));
    const ivBase64 = btoa(String.fromCharCode(...iv));

    return { iv: ivBase64, ciphertext: ciphertextBase64 };
};

export const decryptMessage = async (ivBase64, ciphertextBase64, aesKey) => {
    try {
        const iv = new Uint8Array(atob(ivBase64).split("").map((c) => c.charCodeAt(0)));
        const ciphertext = new Uint8Array(atob(ciphertextBase64).split("").map((c) => c.charCodeAt(0)));

        // Authenticity check is built into GCM automatically. 
        // It will FAIL and throw if manipulated.
        const decryptedBuffer = await crypto.subtle.decrypt(
            { name: "AES-GCM", iv },
            aesKey,
            ciphertext
        );
        return new TextDecoder().decode(decryptedBuffer);
    } catch (err) {
        throw new Error("Message tampered or invalid key");
    }
};
