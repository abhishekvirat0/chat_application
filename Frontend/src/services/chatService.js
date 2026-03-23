import { generateKeyPair, exportPublicKey, importPublicKey, deriveAesKey, encryptMessage, decryptMessage } from './encryptionService.js';
import * as signalR from '@microsoft/signalr';
import { v4 as uuidv4 } from 'uuid';

class ChatService {
  constructor() {
    this.connection = null;
    this.myId = '';
    this.keyPair = null;
    this.aesKeys = new Map(); // otherUserId -> AesKey
    this.messageHandlers = [];
    this.presenceHandlers = [];
    this.typingHandlers = [];
    this.typingTimeout = null;
  }

  onMessage(handler) { this.messageHandlers.push(handler); }
  onPresence(handler) { this.presenceHandlers.push(handler); }
  onTyping(handler) { this.typingHandlers.push(handler); }

  async connect(userId) {
    this.myId = userId;
    this.keyPair = await generateKeyPair();
    const pubKeyStr = await exportPublicKey(this.keyPair.publicKey);

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl('http://localhost:5000/chathub')
      .withAutomaticReconnect()
      .build();

    this.connection.on('ReceiveMessage', async (msg) => {
      if (msg.type === 'presence') {
        if (msg.data && msg.data !== 'offline') {
          // data contains public key
          const pubKey = await importPublicKey(msg.data);
          const aesKey = await deriveAesKey(this.keyPair.privateKey, pubKey);
          this.aesKeys.set(msg.senderId, aesKey);
          this.presenceHandlers.forEach(h => h(msg.senderId, true));
        } else {
          this.presenceHandlers.forEach(h => h(msg.senderId, false));
        }
      } else if (msg.type === 'chat') {
        const aesKey = this.aesKeys.get(msg.senderId);
        if (aesKey) {
          try {
            const dec = await decryptMessage(msg.signature, msg.data, aesKey); // Using signature for IV
            this.messageHandlers.forEach(h => h(msg.senderId, dec));
          } catch (e) {
            console.error("Message tamper detected:", e);
            this.messageHandlers.forEach(h => h(msg.senderId, "⚠️ [Decryption Failed]"));
          }
        }
      } else if (msg.type === 'typing') {
        this.typingHandlers.forEach(h => h(msg.senderId));
      }
    });

    await this.connection.start();

    // Register 
    await this.connection.invoke('SendMessage', {
      type: 'connect',
      senderId: this.myId,
      receiverId: '',
      data: pubKeyStr,
      signature: ''
    });
  }

  async sendChatMessage(toUserId, plainText) {
    const aesKey = this.aesKeys.get(toUserId);
    if (!aesKey) throw new Error("No secure session established");
    
    const { iv, ciphertext } = await encryptMessage(plainText, aesKey);
    await this.connection.invoke('SendMessage', {
      type: 'chat',
      senderId: this.myId,
      receiverId: toUserId,
      data: ciphertext,
      signature: iv // iv helps receiver decrypt
    });
  }

  async sendTyping(toUserId) {
    if (!this.connection) return;
    await this.connection.invoke('SendMessage', {
      type: 'typing',
      senderId: this.myId,
      receiverId: toUserId,
      data: '',
      signature: ''
    });
  }
}

export const chatService = new ChatService();
