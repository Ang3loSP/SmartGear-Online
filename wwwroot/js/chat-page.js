// ============================================================================
// SmartGear Online — Chat Page (Chat/Index)
// Moved inline JS from Chat/Index.cshtml to external file per zero-inline policy.
// ============================================================================

(function () {
    'use strict';

    var currentUserId = document.querySelector('meta[name="current-user-id"]')?.content || null;
    var isAdmin = document.querySelector('meta[name="is-admin"]')?.content === 'true';
    var privateTarget = null;

    var connection = new signalR.HubConnectionBuilder()
        .withUrl('/chathub')
        .configureLogging(signalR.LogLevel.Warning)
        .withAutomaticReconnect()
        .build();

    var messagesEl = document.getElementById('chatMessages');
    var typingEl = document.getElementById('typingIndicator');
    var typingTextEl = document.getElementById('typingText');
    var statusBadge = document.getElementById('connectionBadge');
    var input = document.getElementById('messageInput');
    var sendBtn = document.getElementById('sendButton');

    function scrollToBottom() {
        if (messagesEl) messagesEl.scrollTop = messagesEl.scrollHeight;
    }

    function setStatus(state) {
        statusBadge.className = 'sg-px-2 sg-py-0.5 sg-rounded-btn sg-text-[10px] sg-font-bold';
        if (state === 'connected') {
            statusBadge.className += ' sg-bg-emerald/20 sg-border sg-border-emerald/30 sg-text-emerald';
            statusBadge.textContent = 'Connected';
        } else if (state === 'connecting') {
            statusBadge.className += ' sg-bg-surface sg-border sg-text-zinc-400';
            statusBadge.textContent = 'Connecting...';
        } else {
            statusBadge.className += ' sg-bg-red-700/20 sg-border sg-border-red-700/30 sg-text-red-400';
            statusBadge.textContent = 'Disconnected';
        }
    }

    function appendMessage(msg) {
        if (!messagesEl) return;
        var wrapper = document.createElement('div');
        wrapper.className = 'sg-flex sg-items-start sg-gap-3 sg-max-w-[85%]';
        var isSelf = msg.userId === currentUserId;

        var bubble = document.createElement('div');
        bubble.className = 'sg-px-3 sg-py-2 sg-rounded-card sg-border ' + (isSelf ? 'sg-bg-surface sg-text-primary ml-auto' : 'sg-bg-obsidian sg-text-zinc-200');
        bubble.textContent = msg.message;

        var meta = document.createElement('div');
        meta.className = 'sg-text-[10px] sg-text-muted';
        meta.textContent = msg.userName + '  ' + (msg.timestamp || '');

        wrapper.appendChild(isSelf ? bubble : meta);
        if (!isSelf) {
            var name = document.createElement('div');
            name.className = 'sg-text-xs sg-font-semibold sg-text-primary';
            name.textContent = msg.userName;
            wrapper.insertBefore(name, bubble);
            wrapper.appendChild(bubble);
            wrapper.appendChild(meta);
        }
        messagesEl.appendChild(wrapper);
        scrollToBottom();
    }

    function appendSystemMessage(text) {
        if (!messagesEl) return;
        var el = document.createElement('div');
        el.className = 'sg-flex sg-justify-center';
        el.innerHTML = '<span class="sg-px-2 sg-py-1 sg-rounded-btn sg-bg-surface sg-border sg-text-[10px] sg-text-zinc-500">' + text + '</span>';
        messagesEl.appendChild(el);
        scrollToBottom();
    }

    function setTyping(userName, isTyping, excludeSelf) {
        if (!typingEl || !typingTextEl) return;
        if (excludeSelf && userName === currentUserId) return;
        if (isTyping && userName === currentUserId) return;
        typingEl.classList.toggle('sg-hidden', !isTyping);
        typingTextEl.textContent = isTyping ? (userName + ' is typing...') : '';
    }

    function renderUsers(users) {
        var list = document.getElementById('activeUsersList');
        var count = document.getElementById('userCount');
        if (!list) return;
        if (!users) users = [];
        var onlineUsers = users.filter(function (u) { return u.userId !== currentUserId; });
        list.innerHTML = '';
        count.textContent = onlineUsers.length + ' user' + (onlineUsers.length === 1 ? '' : 's') + ' online';
        if (onlineUsers.length === 0) {
            var empty = document.createElement('li');
            empty.className = 'sg-text-xs sg-text-muted sg-py-3';
            empty.textContent = 'No customers online right now.';
            list.appendChild(empty);
            return;
        }
        onlineUsers.forEach(function (u) {
            var li = document.createElement('li');
            li.className = 'sg-flex sg-items-center sg-justify-between sg-p-3 sg-text-xs sg-border-b';
            var name = document.createElement('span');
            name.className = 'sg-text-zinc-200';
            name.textContent = u.userName;
            var btn = document.createElement('button');
            btn.type = 'button';
            btn.className = 'sg-px-2 sg-py-1 sg-rounded-btn sg-text-xs sg-text-cobalt sg-hover:bg-cobalt/20 sg-transition';
            btn.innerHTML = '<i class="fas fa-lock"></i>';
            btn.onclick = function () { setPrivateTarget(u); };
            li.appendChild(name);
            li.appendChild(btn);
            list.appendChild(li);
        });
    }

    function setPrivateTarget(user) {
        privateTarget = { userId: user.userId, userName: user.userName };
        document.getElementById('privateTargetBar').classList.remove('sg-hidden');
        document.getElementById('privateTargetName').textContent = user.userName;
        input.placeholder = 'Private message to ' + user.userName + '...';
        input.focus();
    }

    function clearPrivateTarget() {
        privateTarget = null;
        document.getElementById('privateTargetBar').classList.add('sg-hidden');
        input.placeholder = 'Type a message to the team...';
        input.focus();
    }

    connection.on('ReceiveMessage', appendMessage);
    connection.on('ReceiveMessageHistory', messages => {
        if (!messages || !messages.length) return;
        messages.forEach(appendMessage);
        scrollToBottom();
    });
    connection.on('ReceivePrivateMessage', appendMessage);
    connection.on('PrivateMessageSent', appendMessage);
    connection.on('UserTyping', function (userName, isTyping) { setTyping(userName, isTyping, true); });
    connection.on('UserCountUpdated', function (count) {
        var el = document.getElementById('userCount');
        if (el) el.textContent = count + ' users online';
    });
    connection.on('UserConnected', function (data) { appendSystemMessage(data.userName + ' has joined the chat'); });
    connection.on('UserDisconnected', function (data) { appendSystemMessage(data.userName + ' has left the chat'); });
    connection.on('ActiveUsersList', renderUsers);
    connection.on('ErrorMessage', function (message) { appendSystemMessage(message); });

    function sendMessage() {
        var text = input.value.trim();
        if (!text) return;
        if (connection.state !== signalR.HubConnectionState.Connected) {
            appendSystemMessage('You are not connected yet. Please wait...');
            return;
        }
        if (privateTarget) {
            connection.invoke('SendPrivateMessage', privateTarget.userId, text).catch(function (err) { console.error(err); });
        } else {
            connection.invoke('SendMessage', text).catch(function (err) { console.error(err); });
        }
        if (currentUserId) { connection.invoke('UserTyping', currentUserId, false).catch(function () { }); }
        input.value = '';
        input.focus();
    }

    sendBtn.addEventListener('click', sendMessage);
    input.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); sendMessage(); }
    });
    input.addEventListener('input', function () {
        if (currentUserId && connection.state === signalR.HubConnectionState.Connected) {
            connection.invoke('UserTyping', currentUserId, true).catch(function () { });
        }
    });
    document.getElementById('cancelPrivateBtn').addEventListener('click', clearPrivateTarget);

    connection.onreconnecting(function () { setStatus('connecting'); });
    connection.onreconnected(function () {
        setStatus('connected');
        if (isAdmin) { connection.invoke('GetActiveUsers').then(renderUsers).catch(function () { }); }
    });
    connection.onclose(function () { setStatus('disconnected'); });

    connection.start()
        .then(function () {
            setStatus('connected');
            appendSystemMessage('Connected to live support. Welcome to SmartGear!');
            if (isAdmin) { connection.invoke('GetActiveUsers').then(renderUsers).catch(function () { }); }
            else {
                var usersPanel = document.getElementById('activeUsersPanel');
                if (usersPanel) usersPanel.classList.add('sg-hidden');
            }
        })
        .catch(function (err) {
            setStatus('disconnected');
            appendSystemMessage('Failed to connect to chat: ' + err.message);
        });
})();